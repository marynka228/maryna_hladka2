using maryna_hladka2.Models;

namespace maryna_hladka2.Services
{
    public interface IAuthApi
    {
        // null, якщо логін або пароль невірні. Мережеві помилки кидають виняток.
        Task<AuthToken?> AuthenticateAsync(string login, string password, CancellationToken ct = default);
    }
}
