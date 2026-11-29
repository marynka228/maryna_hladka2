using maryna_hladka2.Models;

namespace maryna_hladka2.Services
{
    public interface IAuthService
    {
        Task<LoginResult> LoginAsync(string login, string password);

        // Біометричний вхід можливий, якщо токен уже збережено, біометрію ввімкнено і пристрій її підтримує
        Task<bool> CanUseBiometricLoginAsync();
        Task<LoginResult> LoginWithBiometricsAsync();

        bool IsBiometricEnabled { get; }
        Task<bool> IsBiometricAvailableAsync();
        Task<bool> EnableBiometricAsync();
        void DisableBiometric();

        void Logout();
    }
}
