using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using RemoteControl.Common.Exceptions;

namespace RemoteControl.Business.Files
{
    public sealed class MultipartPart : IDisposable
    {
        public string Name { get; set; }
        public string FileName { get; set; }
        public string ContentType { get; set; }
        public Stream Content { get; set; }

        public void Dispose()
        {
            if (Content != null) Content.Dispose();
        }
    }

    public static class MultipartReader
    {
        public static IEnumerable<MultipartPart> Read(Stream input, string boundary, long maxPartBytes)
        {
            if (input == null) throw new ArgumentNullException("input");
            if (string.IsNullOrEmpty(boundary)) throw new ValidationException("Missing multipart boundary.");

            byte[] delimiter = Encoding.ASCII.GetBytes("--" + boundary);
            byte[] crlf = new byte[] { 13, 10 };

            using (BufferedStream buffered = new BufferedStream(input, 8192))
            {
                if (!SkipToDelimiter(buffered, delimiter))
                {
                    throw new ValidationException("Multipart payload is malformed.");
                }

                while (true)
                {
                    byte[] trailer = new byte[2];
                    int read = ReadFully(buffered, trailer, 0, 2);
                    if (read < 2) yield break;

                    if (trailer[0] == (byte)'-' && trailer[1] == (byte)'-')
                    {
                        yield break;
                    }
                    if (trailer[0] != 13 || trailer[1] != 10)
                    {
                        throw new ValidationException("Multipart payload is malformed.");
                    }

                    string headerBlock = ReadHeaderBlock(buffered);
                    Dictionary<string, string> headers = ParseHeaders(headerBlock);

                    string name, fileName;
                    ParseContentDisposition(headers, out name, out fileName);
                    string contentType;
                    headers.TryGetValue("content-type", out contentType);

                    MemoryStream contentStream = new MemoryStream();
                    ReadUntilDelimiter(buffered, delimiter, contentStream, maxPartBytes);
                    contentStream.Position = 0;

                    yield return new MultipartPart
                    {
                        Name = name,
                        FileName = fileName,
                        ContentType = contentType,
                        Content = contentStream
                    };
                }
            }
        }

        private static bool SkipToDelimiter(Stream stream, byte[] delimiter)
        {
            int matched = 0;
            int b;
            while ((b = stream.ReadByte()) != -1)
            {
                if ((byte)b == delimiter[matched])
                {
                    matched++;
                    if (matched == delimiter.Length) return true;
                }
                else
                {
                    matched = (byte)b == delimiter[0] ? 1 : 0;
                }
            }
            return false;
        }

        private static string ReadHeaderBlock(Stream stream)
        {
            StringBuilder sb = new StringBuilder(256);
            int state = 0;
            int b;
            while ((b = stream.ReadByte()) != -1)
            {
                sb.Append((char)b);
                switch (state)
                {
                    case 0: state = b == 13 ? 1 : 0; break;
                    case 1: state = b == 10 ? 2 : 0; break;
                    case 2: state = b == 13 ? 3 : 0; break;
                    case 3:
                        if (b == 10) return sb.ToString();
                        state = 0;
                        break;
                }
                if (sb.Length > 8192)
                {
                    throw new ValidationException("Multipart header too large.");
                }
            }
            throw new ValidationException("Unexpected end of multipart headers.");
        }

        private static Dictionary<string, string> ParseHeaders(string block)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(
                StringComparer.OrdinalIgnoreCase);

            string[] lines = block.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                int colon = line.IndexOf(':');
                if (colon <= 0) continue;
                string name = line.Substring(0, colon).Trim();
                string value = line.Substring(colon + 1).Trim();
                result[name] = value;
            }
            return result;
        }

        private static void ParseContentDisposition(Dictionary<string, string> headers,
            out string name, out string fileName)
        {
            name = null;
            fileName = null;

            string disposition;
            if (!headers.TryGetValue("content-disposition", out disposition)) return;

            string[] parts = disposition.Split(';');
            foreach (string part in parts)
            {
                string trimmed = part.Trim();
                if (trimmed.StartsWith("name=", StringComparison.OrdinalIgnoreCase))
                {
                    name = Unquote(trimmed.Substring(5));
                }
                else if (trimmed.StartsWith("filename=", StringComparison.OrdinalIgnoreCase))
                {
                    fileName = Unquote(trimmed.Substring(9));
                }
            }
        }

        private static string Unquote(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            if (value.Length >= 2 && value[0] == '"' && value[value.Length - 1] == '"')
            {
                return value.Substring(1, value.Length - 2);
            }
            return value;
        }

        private static void ReadUntilDelimiter(Stream stream, byte[] delimiter, Stream output, long maxBytes)
        {
            int state = 0;
            long written = 0;
            byte[] buffer = new byte[delimiter.Length + 2];
            int bufferLen = 0;

            int b;
            while ((b = stream.ReadByte()) != -1)
            {
                byte current = (byte)b;

                if (state == 0 && current == 13)
                {
                    state = 1;
                    buffer[bufferLen++] = current;
                }
                else if (state == 1 && current == 10)
                {
                    state = 2;
                    buffer[bufferLen++] = current;
                }
                else if (state >= 2 && state - 2 < delimiter.Length && current == delimiter[state - 2])
                {
                    buffer[bufferLen++] = current;
                    state++;
                    if (state - 2 == delimiter.Length) return;
                }
                else
                {
                    for (int i = 0; i < bufferLen; i++)
                    {
                        output.WriteByte(buffer[i]);
                        written++;
                        if (written > maxBytes)
                        {
                            throw new ValidationException("Multipart part exceeds size limit.");
                        }
                    }
                    bufferLen = 0;
                    state = 0;

                    output.WriteByte(current);
                    written++;
                    if (written > maxBytes)
                    {
                        throw new ValidationException("Multipart part exceeds size limit.");
                    }
                }
            }

            throw new ValidationException("Unexpected end of multipart content.");
        }

        private static int ReadFully(Stream stream, byte[] buffer, int offset, int count)
        {
            int read = 0;
            while (read < count)
            {
                int n = stream.Read(buffer, offset + read, count - read);
                if (n == 0) break;
                read += n;
            }
            return read;
        }
    }
}
