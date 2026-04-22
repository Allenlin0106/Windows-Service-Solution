using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using RemoteControl.Api.Routing;
using RemoteControl.Business.Files;
using RemoteControl.Common;
using RemoteControl.Common.Dtos;
using RemoteControl.Common.Exceptions;
using RemoteControl.Common.Json;
using RemoteControl.DataAccess;

namespace RemoteControl.Api.Controllers
{
    public sealed class FilesController
    {
        private readonly IFileService _files;
        private readonly IConfigurationProvider _config;

        public FilesController(IFileService files, IConfigurationProvider config)
        {
            if (files == null) throw new ArgumentNullException("files");
            if (config == null) throw new ArgumentNullException("config");
            _files = files;
            _config = config;
        }

        [Route("GET", "/api/v1/files")]
        public Task List(HttpRequestContext context)
        {
            RequireAuth(context);
            return WriteJsonAsync(context, 200,
                ApiResponse<System.Collections.Generic.IEnumerable<FileMetadata>>.Ok(_files.List()));
        }

        [Route("GET", "/api/v1/files/download")]
        public async Task Download(HttpRequestContext context)
        {
            RequireAuth(context);

            string name = context.Request.QueryString["name"];
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ValidationException("Query parameter 'name' is required.");
            }

            FileMetadata metadata = _files.GetMetadata(name);

            context.Response.StatusCode = 200;
            context.Response.ContentType = "application/octet-stream";
            context.Response.ContentLength64 = metadata.SizeBytes;
            context.Response.Headers["Content-Disposition"] =
                "attachment; filename=\"" + SanitizeHeader(metadata.Name) + "\"; " +
                "filename*=UTF-8''" + Uri.EscapeDataString(metadata.Name);

            using (Stream source = _files.OpenRead(name))
            using (Stream output = context.Response.OutputStream)
            {
                await source.CopyToAsync(output, 81920).ConfigureAwait(false);
            }
        }

        [Route("POST", "/api/v1/files/upload")]
        public async Task Upload(HttpRequestContext context)
        {
            RequireAuth(context);

            string contentType = context.Request.ContentType ?? string.Empty;
            if (!contentType.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException("Content-Type must be multipart/form-data.");
            }

            string boundary = ExtractBoundary(contentType);
            if (string.IsNullOrEmpty(boundary))
            {
                throw new ValidationException("Missing multipart boundary.");
            }

            long maxPart = _config.Current.MaxUploadBytes;
            FileMetadata uploaded = null;

            foreach (MultipartPart part in MultipartReader.Read(context.RequestBody, boundary, maxPart))
            {
                using (part)
                {
                    if (string.IsNullOrEmpty(part.FileName)) continue;
                    uploaded = _files.Upload(part.FileName, part.Content, part.Content.Length);
                    break;
                }
            }

            if (uploaded == null)
            {
                throw new ValidationException("No file part found in request.");
            }

            await WriteJsonAsync(context, 201, ApiResponse<FileMetadata>.Ok(uploaded)).ConfigureAwait(false);
        }

        [Route("GET", "/api/v1/files/metadata")]
        public Task Metadata(HttpRequestContext context)
        {
            RequireAuth(context);
            string name = context.Request.QueryString["name"];
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ValidationException("Query parameter 'name' is required.");
            }
            return WriteJsonAsync(context, 200, ApiResponse<FileMetadata>.Ok(_files.GetMetadata(name)));
        }

        private static void RequireAuth(HttpRequestContext context)
        {
            if (context.Principal == null)
            {
                throw new UnauthorizedException("Authentication required.");
            }
        }

        private static string ExtractBoundary(string contentType)
        {
            const string marker = "boundary=";
            int idx = contentType.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return null;
            string value = contentType.Substring(idx + marker.Length).Trim();
            int semi = value.IndexOf(';');
            if (semi >= 0) value = value.Substring(0, semi).Trim();
            if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
            {
                value = value.Substring(1, value.Length - 2);
            }
            return value;
        }

        private static string SanitizeHeader(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            StringBuilder sb = new StringBuilder(value.Length);
            foreach (char c in value)
            {
                if (c < 32 || c == 127 || c == '"' || c == '\\') continue;
                sb.Append(c);
            }
            return sb.ToString();
        }

        private static async Task WriteJsonAsync<T>(HttpRequestContext context, int status,
            ApiResponse<T> payload)
        {
            payload.CorrelationId = context.CorrelationId;
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json; charset=utf-8";
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtil.Serialize(payload));
            using (Stream output = context.Response.OutputStream)
            {
                await output.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
            }
        }
    }
}
