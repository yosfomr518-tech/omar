using System;
using System.Collections.Generic;
using System.IO;
using System.Net;

namespace Omar.Backend.Http
{
    internal sealed class StaticFileService
    {
        private static readonly IDictionary<string, string> ContentTypes =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { ".css", "text/css; charset=utf-8" },
                { ".eot", "application/vnd.ms-fontobject" },
                { ".gif", "image/gif" },
                { ".htm", "text/html; charset=utf-8" },
                { ".html", "text/html; charset=utf-8" },
                { ".ico", "image/x-icon" },
                { ".jpeg", "image/jpeg" },
                { ".jpg", "image/jpeg" },
                { ".js", "text/javascript; charset=utf-8" },
                { ".json", "application/json; charset=utf-8" },
                { ".map", "application/json; charset=utf-8" },
                { ".mjs", "text/javascript; charset=utf-8" },
                { ".otf", "font/otf" },
                { ".png", "image/png" },
                { ".svg", "image/svg+xml" },
                { ".ttf", "font/ttf" },
                { ".txt", "text/plain; charset=utf-8" },
                { ".wasm", "application/wasm" },
                { ".webmanifest", "application/manifest+json; charset=utf-8" },
                { ".webp", "image/webp" },
                { ".woff", "font/woff" },
                { ".woff2", "font/woff2" }
            };

        private readonly string _rootDirectory;
        private readonly string _rootPrefix;

        public StaticFileService(string rootDirectory)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
                throw new ArgumentException("A frontend root directory is required.", "rootDirectory");

            _rootDirectory = Path.GetFullPath(rootDirectory);
            _rootPrefix = _rootDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
        }

        public void Serve(HttpListenerContext context)
        {
            var method = context.Request.HttpMethod;
            if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(method, "HEAD", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = (int)HttpStatusCode.MethodNotAllowed;
                context.Response.Headers[HttpResponseHeader.Allow] = "GET, HEAD";
                context.Response.Close();
                return;
            }

            string filePath;
            if (!TryResolvePath(context.Request.RawUrl, out filePath) || !File.Exists(filePath))
            {
                WriteNotFound(context.Response);
                return;
            }

            using (var file = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                context.Response.StatusCode = (int)HttpStatusCode.OK;
                context.Response.ContentType = GetContentType(filePath);
                context.Response.ContentLength64 = file.Length;
                if (string.Equals(method, "HEAD", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.Close();
                    return;
                }

                file.CopyTo(context.Response.OutputStream);
                context.Response.Close();
            }
        }

        internal bool TryResolvePath(string rawUrl, out string filePath)
        {
            filePath = null;
            if (string.IsNullOrWhiteSpace(rawUrl))
                return false;

            var queryIndex = rawUrl.IndexOf('?');
            var encodedPath = queryIndex < 0 ? rawUrl : rawUrl.Substring(0, queryIndex);
            if (string.IsNullOrEmpty(encodedPath) || encodedPath[0] != '/')
                return false;

            var decodedPath = encodedPath;
            for (var attempt = 0; attempt < 8; attempt++)
            {
                string nextPath;
                try
                {
                    nextPath = Uri.UnescapeDataString(decodedPath);
                }
                catch (UriFormatException)
                {
                    return false;
                }

                if (string.Equals(nextPath, decodedPath, StringComparison.Ordinal))
                    break;
                decodedPath = nextPath;
                if (attempt == 7)
                    return false;
            }

            if (decodedPath.IndexOf('\0') >= 0 ||
                decodedPath.IndexOf('\\') >= 0 ||
                decodedPath.IndexOf(':') >= 0 ||
                decodedPath.IndexOf("..", StringComparison.Ordinal) >= 0)
                return false;

            var relativePath = decodedPath.TrimStart('/');
            if (relativePath.Length == 0)
                relativePath = "index.html";

            try
            {
                var fullPath = Path.GetFullPath(Path.Combine(
                    _rootDirectory,
                    relativePath.Replace('/', Path.DirectorySeparatorChar)));
                if (!fullPath.StartsWith(_rootPrefix, StringComparison.OrdinalIgnoreCase))
                    return false;

                filePath = fullPath;
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
            catch (PathTooLongException)
            {
                return false;
            }
        }

        internal static string GetContentType(string filePath)
        {
            string contentType;
            return ContentTypes.TryGetValue(Path.GetExtension(filePath), out contentType)
                ? contentType
                : "application/octet-stream";
        }

        private static void WriteNotFound(HttpListenerResponse response)
        {
            var body = System.Text.Encoding.UTF8.GetBytes("Not Found");
            response.StatusCode = (int)HttpStatusCode.NotFound;
            response.ContentType = "text/plain; charset=utf-8";
            response.ContentLength64 = body.Length;
            response.OutputStream.Write(body, 0, body.Length);
            response.Close();
        }
    }
}
