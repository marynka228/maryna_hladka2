namespace maryna_hladka2.Models
{
    // Відповідь сервера на успішну автентифікацію
    public record AuthToken(string AccessToken);

    // Дані, які клієнт дістає з токена (claims)
    public record TokenInfo(string UserName, UserRole Role, DateTime ExpiresUtc);

    public enum LoginResult
    {
        Success,
        InvalidCredentials,
        NetworkError,
        CertificateError,   // сертифікат сервера не збігся з pin
        SessionExpired,     // токена немає або він застарів
        BiometricFailed
    }

    // Обліковий запис для екрана керування користувачами (без пароля)
    public record UserAccount(string Login, string DisplayName, UserRole Role)
    {
        public string RoleText => Role.ToDisplayName();
    }
}
