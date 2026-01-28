using System;
using System.Linq;
using System.Net;

namespace WebSplit
{
    internal static class LinkUtils
    {
        public static string NormalizeUrl(string url)
        {
            var trimmed = (url ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                return trimmed;
            }

            if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed;
            }

            return "https://" + trimmed;
        }

        public static bool TryExtractYouTubeVideoId(string input, out string videoId)
        {
            videoId = null;
            var trimmed = (input ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                return false;
            }

            if (IsValidYouTubeId(trimmed))
            {
                videoId = trimmed;
                return true;
            }

            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
            {
                return false;
            }

            var host = uri.Host ?? string.Empty;
            var path = (uri.AbsolutePath ?? string.Empty).Trim('/');

            if (host.EndsWith("youtu.be", StringComparison.OrdinalIgnoreCase))
            {
                var candidate = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                if (IsValidYouTubeId(candidate))
                {
                    videoId = candidate;
                    return true;
                }
            }

            if (host.IndexOf("youtube.com", StringComparison.OrdinalIgnoreCase) >= 0 ||
                host.IndexOf("youtube-nocookie.com", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (path.StartsWith("embed/", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("shorts/", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("live/", StringComparison.OrdinalIgnoreCase))
                {
                    var parts = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2 && IsValidYouTubeId(parts[1]))
                    {
                        videoId = parts[1];
                        return true;
                    }
                }

                if (string.Equals(path, "watch", StringComparison.OrdinalIgnoreCase))
                {
                    var v = GetQueryParam(uri.Query, "v");
                    if (IsValidYouTubeId(v))
                    {
                        videoId = v;
                        return true;
                    }
                }
            }

            return false;
        }

        public static bool IsValidYouTubeId(string candidate)
        {
            if (string.IsNullOrWhiteSpace(candidate) || candidate.Length != 11)
            {
                return false;
            }

            foreach (var ch in candidate)
            {
                if (!(char.IsLetterOrDigit(ch) || ch == '_' || ch == '-'))
                {
                    return false;
                }
            }

            return true;
        }

        private static string GetQueryParam(string query, string key)
        {
            if (string.IsNullOrEmpty(query) || string.IsNullOrEmpty(key))
            {
                return null;
            }

            var q = query;
            if (q.StartsWith("?", StringComparison.Ordinal))
            {
                q = q.Substring(1);
            }

            var parts = q.Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                var idx = part.IndexOf('=');
                var k = idx >= 0 ? part.Substring(0, idx) : part;
                if (!string.Equals(WebUtility.UrlDecode(k), key, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var v = idx >= 0 ? part.Substring(idx + 1) : string.Empty;
                return WebUtility.UrlDecode(v);
            }

            return null;
        }
    }
}
