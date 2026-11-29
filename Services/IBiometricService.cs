namespace maryna_hladka2.Services
{
    public interface IBiometricService
    {
        // Чи є на пристрої біометрія, налаштована користувачем
        Task<bool> IsAvailableAsync();

        // Показує системне вікно (відбиток, Face ID). true, якщо користувача підтверджено.
        Task<bool> AuthenticateAsync(string title, string reason);
    }
}
