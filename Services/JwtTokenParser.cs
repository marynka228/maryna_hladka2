using System.Text;
using System.Text.Json;
using maryna_hladka2.Models;

namespace maryna_hladka2.Services
{
    // Читає claims з payload JWT. Підпис на клієнті НЕ перевіряється (у нас немає ключа сервера),
    // тому роль із токена годиться лише для UI. Справжню перевірку прав робить сервер.
    public static class JwtTokenParser
    {
        public static TokenInfo? TryParse(string? token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;

            var parts = token.Split('.');
            if (parts.Length != 3) return null;

            try
            {
                using var doc = JsonDocument.Parse(Base64UrlDecode(parts[1]));
                var root = doc.RootElement;

                var name = root.TryGetProperty("name", out var n) ? n.GetString()
                         : root.TryGetProperty("sub", out var s) ? s.GetString() : null;

                if (!root.TryGetProperty("role", out var r) ||
                    !Enum.TryParse<UserRole>(r.GetString(), ignoreCase: true, out var role))
                    return null;

                if (!root.TryGetProperty("exp", out var e) || !e.TryGetInt64(out var exp))
                    return null;

                return new TokenInfo(name ?? "користувач", role, DateTimeOffset.FromUnixTimeSeconds(exp).UtcDateTime);
            }
            catch (Exception)
            {
                return null;   // пошкоджений токен
            }
        }

        public static string Base64UrlEncode(byte[] data) =>
            Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static byte[] Base64UrlDecode(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            s = s.PadRight(s.Length + (4 - s.Length % 4) % 4, '=');
            return Convert.FromBase64String(s);
        }
    }
}
