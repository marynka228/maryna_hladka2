using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using maryna_hladka2.Models;

namespace maryna_hladka2.Services
{
    // Заглушка сервера автентифікації: повертає JWT-подібний токен із claim "role".
    public class FakeAuthApi : IAuthApi
    {
        private readonly ILogger<FakeAuthApi> _logger;

        public FakeAuthApi(ILogger<FakeAuthApi> logger) => _logger = logger;

        public async Task<AuthToken?> AuthenticateAsync(string login, string password, CancellationToken ct = default)
        {
            await Task.Delay(600, ct);   // імітація мережевого запиту

            var user = DemoUsers.All.FirstOrDefault(u =>
                string.Equals(u.Login, login, StringComparison.OrdinalIgnoreCase) && u.Password == password);

            if (user is null)
            {
                _logger.LogDebug("FakeAuthApi: невірні облікові дані");
                return null;
            }

            var header = JwtTokenParser.Base64UrlEncode(Encoding.UTF8.GetBytes("{\"alg\":\"none\",\"typ\":\"JWT\"}"));
            var payload = JwtTokenParser.Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new
            {
                sub = user.Login,
                name = user.DisplayName,
                role = user.Role.ToString(),
                exp = DateTimeOffset.UtcNow.AddDays(7).ToUnixTimeSeconds()
            }));

            return new AuthToken($"{header}.{payload}.demo-signature");
        }
    }
}
