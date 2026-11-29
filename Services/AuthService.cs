using System.Security.Authentication;
using Microsoft.Extensions.Logging;
using maryna_hladka2.Models;

namespace maryna_hladka2.Services
{
    public class AuthService : IAuthService
    {
        private const string TokenKey = "auth_token";
        private const string BiometricKey = "biometric_enabled";

        private readonly IAuthApi _api;
        private readonly ISessionService _session;
        private readonly IBiometricService _biometric;
        private readonly ILogger<AuthService> _logger;

        public AuthService(IAuthApi api, ISessionService session, IBiometricService biometric, ILogger<AuthService> logger)
        {
            _api = api;
            _session = session;
            _biometric = biometric;
            _logger = logger;
        }

        public bool IsBiometricEnabled => Preferences.Default.Get(BiometricKey, false);

        public async Task<LoginResult> LoginAsync(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
                return LoginResult.InvalidCredentials;

            AuthToken? token;
            try
            {
                token = await _api.AuthenticateAsync(login, password);
            }
            catch (HttpRequestException ex) when (ex.InnerException is AuthenticationException)
            {
                _logger.LogWarning(ex, "Вхід заблоковано: сертифікат сервера не пройшов перевірку");
                return LoginResult.CertificateError;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Помилка мережі під час входу");
                return LoginResult.NetworkError;
            }

            if (token is null)
            {
                _logger.LogWarning("Невдала спроба входу: невірний логін або пароль");   // логін і пароль не логуємо
                return LoginResult.InvalidCredentials;
            }

            var info = JwtTokenParser.TryParse(token.AccessToken);
            if (info is null)
            {
                _logger.LogError("Сервер повернув токен у невідомому форматі");
                return LoginResult.NetworkError;
            }

            // Токен лише в захищеному сховищі ОС (Keystore / Keychain)
            try
            {
                await SecureStorage.Default.SetAsync(TokenKey, token.AccessToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SecureStorage недоступний, токен не збережено (біометричний вхід не буде доступний)");
            }

            _session.SignIn(info.UserName, info.Role);
            return LoginResult.Success;
        }

        public async Task<bool> IsBiometricAvailableAsync() => await _biometric.IsAvailableAsync();

        public async Task<bool> CanUseBiometricLoginAsync()
        {
            if (!IsBiometricEnabled) return false;
            if (!await _biometric.IsAvailableAsync()) return false;

            var token = await ReadTokenAsync();
            return token is not null && JwtTokenParser.TryParse(token) is not null;
        }

        public async Task<LoginResult> LoginWithBiometricsAsync()
        {
            var token = await ReadTokenAsync();
            var info = JwtTokenParser.TryParse(token);
            if (info is null || info.ExpiresUtc <= DateTime.UtcNow)
            {
                _logger.LogWarning("Біометричний вхід неможливий: токена немає або він застарів");
                ClearStoredToken();
                return LoginResult.SessionExpired;
            }

            // Біометрія лише розблоковує вже збережений токен, пароль не потрібен
            var confirmed = await _biometric.AuthenticateAsync("Вхід у застосунок", "Підтвердіть особу, щоб увійти");
            if (!confirmed)
            {
                _logger.LogWarning("Біометричну автентифікацію не пройдено");
                return LoginResult.BiometricFailed;
            }

            _session.SignIn(info.UserName, info.Role);
            _logger.LogInformation("Вхід за біометрією виконано");
            return LoginResult.Success;
        }

        public async Task<bool> EnableBiometricAsync()
        {
            if (!await _biometric.IsAvailableAsync()) return false;
            if (await ReadTokenAsync() is null) return false;   // немає що розблоковувати

            var confirmed = await _biometric.AuthenticateAsync("Біометричний вхід", "Підтвердіть, щоб увімкнути вхід за біометрією");
            if (!confirmed) return false;

            Preferences.Default.Set(BiometricKey, true);
            _logger.LogInformation("Біометричний вхід увімкнено");
            return true;
        }

        public void DisableBiometric()
        {
            Preferences.Default.Remove(BiometricKey);
            _logger.LogInformation("Біометричний вхід вимкнено");
        }

        public void Logout()
        {
            ClearStoredToken();
            Preferences.Default.Remove(BiometricKey);
            _session.SignOut();
        }

        private async Task<string?> ReadTokenAsync()
        {
            try { return await SecureStorage.Default.GetAsync(TokenKey); }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не вдалося прочитати токен із SecureStorage");
                return null;
            }
        }

        private void ClearStoredToken()
        {
            try { SecureStorage.Default.Remove(TokenKey); }
            catch (Exception ex) { _logger.LogWarning(ex, "Не вдалося видалити токен із SecureStorage"); }
        }
    }
}
