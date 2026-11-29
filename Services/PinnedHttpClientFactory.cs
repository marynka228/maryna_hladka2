using System.Net.Http;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging;

namespace maryna_hladka2.Services
{
    // Створює HttpClient, який приймає лише сервер із очікуваним публічним ключем (public key pinning).
    public class PinnedHttpClientFactory
    {
        private readonly ILogger<PinnedHttpClientFactory> _logger;
        private HttpClient? _client;

        public PinnedHttpClientFactory(ILogger<PinnedHttpClientFactory> logger) => _logger = logger;

        public HttpClient GetClient() => _client ??= Create();

        private HttpClient Create()
        {
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (request, cert, chain, errors) =>
                    ValidateServerCertificate(request.RequestUri?.Host, cert, errors)
            };
            return new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
        }

        public bool ValidateServerCertificate(string? host, X509Certificate2? cert, SslPolicyErrors errors)
        {
            // 1. Звичайна перевірка ланцюга й імені хоста. Pinning її доповнює, а не замінює.
            if (errors != SslPolicyErrors.None)
            {
                _logger.LogWarning("Сертифікат {Host} відхилено системою: {Errors}", host, errors);
                return false;
            }
            if (cert is null) return false;

            // 2. Порівнюємо хеш публічного ключа з дозволеним списком
            var hash = Convert.ToBase64String(SHA256.HashData(cert.PublicKey.ExportSubjectPublicKeyInfo()));
            var pinned = SecurityConfig.PinnedPublicKeyHashes.Any(p =>
                !string.IsNullOrWhiteSpace(p) && string.Equals(p, hash, StringComparison.Ordinal));

            if (!pinned)
                _logger.LogWarning("Pinning: сертифікат {Host} не збігається з очікуваним. Отриманий хеш ключа: {Hash}", host, hash);
            else
                _logger.LogDebug("Pinning: сертифікат {Host} підтверджено", host);

            return pinned;
        }

        // Перевірка з'єднання для екрана «Налаштування»: повертає зрозуміле повідомлення
        public async Task<string> CheckAsync()
        {
            if (SecurityConfig.PinnedPublicKeyHashes.All(string.IsNullOrWhiteSpace))
                return "Pin не налаштовано. Заповніть SecurityConfig.PinnedPublicKeyHashes.";

            try
            {
                using var response = await GetClient().GetAsync(SecurityConfig.ApiBaseUrl);
                _logger.LogInformation("Перевірка pinning успішна, HTTP {Status}", (int)response.StatusCode);
                return $"Сертифікат сервера збігається з pin. Відповідь: HTTP {(int)response.StatusCode}.";
            }
            catch (HttpRequestException ex) when (ex.InnerException is AuthenticationException)
            {
                _logger.LogWarning(ex, "Перевірка pinning не пройдена");
                return "З'єднання заблоковано: сертифікат сервера не збігається з очікуваним (pinning).";
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Помилка мережі під час перевірки pinning");
                return "Помилка мережі: " + ex.Message;
            }
        }
    }
}
