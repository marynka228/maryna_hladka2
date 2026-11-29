using System.Net;
using System.Net.Http.Json;
using maryna_hladka2.Models;

namespace maryna_hladka2.Services
{
    // Справжній клієнт сервера автентифікації. Усі запити йдуть через HttpClient з pinning.
    public class HttpAuthApi : IAuthApi
    {
        private readonly PinnedHttpClientFactory _factory;

        public HttpAuthApi(PinnedHttpClientFactory factory) => _factory = factory;

        private record LoginResponse(string AccessToken);

        public async Task<AuthToken?> AuthenticateAsync(string login, string password, CancellationToken ct = default)
        {
            var url = SecurityConfig.ApiBaseUrl.TrimEnd('/') + "/api/auth/login";
            using var response = await _factory.GetClient().PostAsJsonAsync(url, new { login, password }, ct);

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return null;

            response.EnsureSuccessStatusCode();
            var dto = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: ct);
            return dto is null ? null : new AuthToken(dto.AccessToken);
        }
    }
}
