using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using maryna_hladka2.Models;
using maryna_hladka2.Services;

namespace maryna_hladka2.ViewModels
{
    public class LoginViewModel : ObservableObject
    {
        private const string OfferDeclinedKey = "biometric_offer_declined";

        private readonly IAuthService _auth;
        private readonly IAppNavigator _navigator;
        private readonly ILogger<LoginViewModel> _logger;
        private bool _autoPrompted;

        private string _login = string.Empty;
        public string Login { get => _login; set => SetProperty(ref _login, value); }

        private string _password = string.Empty;
        public string Password { get => _password; set => SetProperty(ref _password, value); }

        private string _errorMessage = string.Empty;
        public string ErrorMessage
        {
            get => _errorMessage;
            private set { if (SetProperty(ref _errorMessage, value)) OnPropertyChanged(nameof(HasError)); }
        }
        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            private set { if (SetProperty(ref _isBusy, value)) OnPropertyChanged(nameof(IsNotBusy)); }
        }
        public bool IsNotBusy => !IsBusy;

        private bool _isBiometricButtonVisible;
        public bool IsBiometricButtonVisible
        {
            get => _isBiometricButtonVisible;
            private set => SetProperty(ref _isBiometricButtonVisible, value);
        }

        public string HintText =>
            "Демо-акаунти:\nadmin / Admin123! (Адміністратор)\ndispatcher / Disp123! (Диспетчер)";

        public IAsyncRelayCommand LoginCommand { get; }
        public IAsyncRelayCommand BiometricLoginCommand { get; }

        public LoginViewModel(IAuthService auth, IAppNavigator navigator, ILogger<LoginViewModel> logger)
        {
            _auth = auth;
            _navigator = navigator;
            _logger = logger;
            LoginCommand = new AsyncRelayCommand(LoginAsync);
            BiometricLoginCommand = new AsyncRelayCommand(BiometricLoginAsync);
        }

        // Викликається, коли екран з'явився. Якщо можна, одразу пропонуємо біометрію.
        public async Task InitializeAsync()
        {
            IsBiometricButtonVisible = await _auth.CanUseBiometricLoginAsync();
            if (IsBiometricButtonVisible && !_autoPrompted)
            {
                _autoPrompted = true;
                await BiometricLoginAsync();
            }
        }

        private async Task LoginAsync()
        {
            if (IsBusy) return;
            ErrorMessage = string.Empty;
            IsBusy = true;
            try
            {
                var result = await _auth.LoginAsync(Login.Trim(), Password);
                if (result != LoginResult.Success)
                {
                    ErrorMessage = MessageFor(result);
                    return;
                }

                Password = string.Empty;
                await OfferBiometricAsync();
                _navigator.ShowMain();
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task BiometricLoginAsync()
        {
            if (IsBusy) return;
            ErrorMessage = string.Empty;
            IsBusy = true;
            try
            {
                var result = await _auth.LoginWithBiometricsAsync();
                if (result == LoginResult.Success)
                    _navigator.ShowMain();
                else
                    ErrorMessage = MessageFor(result);
            }
            finally
            {
                IsBusy = false;
            }
        }

        // Після першого входу паролем пропонуємо увімкнути біометрію (токен уже збережено)
        private async Task OfferBiometricAsync()
        {
            if (_auth.IsBiometricEnabled || Preferences.Default.Get(OfferDeclinedKey, false)) return;
            if (!await _auth.IsBiometricAvailableAsync()) return;

            var page = Application.Current?.Windows.FirstOrDefault()?.Page;
            if (page is null) return;

            var accept = await page.DisplayAlert("Біометричний вхід",
                "Увімкнути вхід за відбитком пальця або Face ID наступного разу?", "Так", "Ні");

            if (accept)
            {
                if (!await _auth.EnableBiometricAsync())
                    _logger.LogWarning("Користувач погодився, але біометрію увімкнути не вдалося");
            }
            else
            {
                Preferences.Default.Set(OfferDeclinedKey, true);
            }
        }

        private static string MessageFor(LoginResult result) => result switch
        {
            LoginResult.InvalidCredentials => "Неправильний логін або пароль",
            LoginResult.NetworkError => "Не вдалося зв'язатися із сервером. Спробуйте пізніше",
            LoginResult.CertificateError => "З'єднання небезпечне: сертифікат сервера не збігається з очікуваним",
            LoginResult.SessionExpired => "Сесія застаріла. Увійдіть за допомогою пароля",
            LoginResult.BiometricFailed => "Біометричну автентифікацію не пройдено",
            _ => string.Empty
        };
    }
}
