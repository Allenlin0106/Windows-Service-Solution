using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using RemoteControl.Common;
using RemoteControl.Common.Dtos;
using RemoteControl.Common.Exceptions;

namespace RemoteControl.DataAccess
{
    public sealed class LocalFileStorage : IFileStorage
    {
        private readonly IConfigurationProvider _config;

        public LocalFileStorage(IConfigurationProvider config)
        {
            if (config == null) throw new ArgumentNullException("config");
            _config = config;
            Directory.CreateDirectory(_config.Current.FileStorageRoot);
        }

        public IEnumerable<FileMetadata> List()
        {
            string root = _config.Current.FileStorageRoot;
            DirectoryInfo dir = new DirectoryInfo(root);
            if (!dir.Exists) yield break;

            foreach (FileInfo f in dir.EnumerateFiles())
            {
                yield return new FileMetadata
                {
                    Name = f.Name,
                    SizeBytes = f.Length,
                    LastWriteUtc = f.LastWriteTimeUtc
                };
            }
        }

        public bool Exists(string name)
        {
            string path = ResolveSafePath(name);
            return File.Exists(path);
        }

        public FileMetadata GetMetadata(string name)
        {
            string path = ResolveSafePath(name);
            FileInfo info = new FileInfo(path);
            if (!info.Exists) throw new NotFoundException("File not found.");

            return new FileMetadata
            {
                Name = info.Name,
                SizeBytes = info.Length,
                LastWriteUtc = info.LastWriteTimeUtc,
                Sha256 = ComputeSha256(path)
            };
        }

        public Stream OpenRead(string name)
        {
            string path = ResolveSafePath(name);
            if (!File.Exists(path)) throw new NotFoundException("File not found.");

            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                bufferSize: 81920, useAsync: false);
        }

        public void Save(string name, Stream source, long? expectedLength)
        {
            if (source == null) throw new ArgumentNullException("source");

            string path = ResolveSafePath(name);
            ValidateExtension(path);

            long maxBytes = _config.Current.MaxUploadBytes;
            if (expectedLength.HasValue && expectedLength.Value > maxBytes)
            {
                throw new ValidationException("File exceeds maximum allowed size.");
            }

            string tempPath = path + ".tmp";
            long written = 0;

            try
            {
                using (FileStream fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write,
                           FileShare.None, bufferSize: 81920, useAsync: false))
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        written += read;
                        if (written > maxBytes)
                        {
                            throw new ValidationException("File exceeds maximum allowed size.");
                        }
                        fs.Write(buffer, 0, read);
                    }
                    fs.Flush(true);
                }

                if (File.Exists(path))
                {
                    File.Delete(path);
                }
                File.Move(tempPath, path);
            }
            catch
            {
                try
                {
                    if (File.Exists(tempPath)) File.Delete(tempPath);
                }
                catch (IOException) { /* swallow */ }
                catch (UnauthorizedAccessException) { /* swallow */ }
                throw;
            }
        }

        public void Delete(string name)
        {
            string path = ResolveSafePath(name);
            if (!File.Exists(path)) throw new NotFoundException("File not found.");
            File.Delete(path);
        }

        private string ResolveSafePath(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ValidationException("File name is required.");
            }

            char[] invalid = Path.GetInvalidFileNameChars();
            if (name.IndexOfAny(invalid) >= 0)
            {
                throw new ValidationException("File name contains invalid characters.");
            }

            string sanitized = Path.GetFileName(name);
            if (!string.Equals(sanitized, name, StringComparison.Ordinal))
            {
                throw new ValidationException("File name must not contain path information.");
            }

            string root = Path.GetFullPath(_config.Current.FileStorageRoot);
            string full = Path.GetFullPath(Path.Combine(root, sanitized));

            string rootWithSep = root.EndsWith(Path.DirectorySeparatorChar.ToString(),
                StringComparison.Ordinal) ? root : root + Path.DirectorySeparatorChar;

            if (!full.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
            {
                throw new ForbiddenException("Resolved path falls outside storage root.");
            }
            return full;
        }

        private void ValidateExtension(string fullPath)
        {
            IList<string> allowed = _config.Current.AllowedFileExtensions;
            if (allowed == null || allowed.Count == 0) return;

            string ext = (Path.GetExtension(fullPath) ?? string.Empty).ToLowerInvariant();
            bool ok = false;
            for (int i = 0; i < allowed.Count; i++)
            {
                if (string.Equals(allowed[i], ext, StringComparison.OrdinalIgnoreCase))
                {
                    ok = true;
                    break;
                }
            }
            if (!ok)
            {
                throw new ValidationException("File extension is not allowed.");
            }
        }

        private static string ComputeSha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(fs);
                return BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
            }
        }
    }
}
