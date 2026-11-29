using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using maryna_hladka2.Models;
using maryna_hladka2.Services;

namespace maryna_hladka2.ViewModels
{
    public class SettingsViewModel : ObservableObject
    {
        private readonly IThemeService _theme;
        private readonly IAppStateService _appState;
        private readonly IDeepLinkService _deepLink;
        private readonly INetworkService _network;
        private readonly ISyncService _sync;
        private readonly ISyncQueueStore _queue;
        private readonly ISyncApi _api;
        private readonly IDiagnosticsService _diagnostics;
        private readonly ISessionService _session;
        private readonly IAuthService _auth;
        private readonly IAppNavigator _navigator;
        private readonly PinnedHttpClientFactory _pinning;
        private readonly ILogger<SettingsViewModel> _logger;

        private bool _isDarkTheme;
        public bool IsDarkTheme
        {
            get => _isDarkTheme;
            set
            {
                if (SetProperty(ref _isDarkTheme, value))
                    _theme.SetDark(value);
            }
        }

        private string _sessionInfo = string.Empty;
        public string SessionInfo
        {
            get => _sessionInfo;
            private set => SetProperty(ref _sessionInfo, value);
        }

        private string _deepLinkStudentId = "1";
        public string DeepLinkStudentId
        {
            get => _deepLinkStudentId;
            set => SetProperty(ref _deepLinkStudentId, value);
        }

        // Перемикач "Імітувати офлайн"
        public bool IsOffline
        {
            get => _network.SimulateOffline;
            set
            {
                if (_network.SimulateOffline != value)
                {
                    _network.SimulateOffline = value;
                    OnPropertyChanged();
                    _ = RefreshSyncInfoAsync();
                }
            }
        }

        private string _syncInfo = string.Empty;
        public string SyncInfo
        {
            get => _syncInfo;
            private set => SetProperty(ref _syncInfo, value);
        }

        public ICommand TestDeepLinkCommand { get; }
        public ICommand SyncNowCommand { get; }
        public ICommand LogDemoCommand { get; }
        public ICommand UnobservedTaskCommand { get; }
        public ICommand CrashCommand { get; }
        public ICommand OpenUserManagementCommand { get; }
        public ICommand LogoutCommand { get; }
        public ICommand CheckPinningCommand { get; }

        public string CurrentUserInfo =>
            $"Користувач: {_session.UserName}\nРоль: {_session.CurrentRole?.ToDisplayName() ?? "-"}";

        // Пункт видно лише адміністратору (керується прив'язкою, а не кодом у View)
        public bool IsAdminPanelVisible => _session.IsInRole(UserRole.Administrator);

        public bool IsBiometricEnabled
        {
            get => _auth.IsBiometricEnabled;
            set
            {
                if (value != _auth.IsBiometricEnabled)
                    _ = ToggleBiometricAsync(value);
            }
        }

        public SettingsViewModel(
            IThemeService theme,
            IAppStateService appState,
            IDeepLinkService deepLink,
            INetworkService network,
            ISyncService sync,
            ISyncQueueStore queue,
            ISyncApi api,
            IDiagnosticsService diagnostics,
            ILogger<SettingsViewModel> logger,
            ISessionService session,
            IAuthService auth,
            IAppNavigator navigator,
            PinnedHttpClientFactory pinning)
        {
            _theme = theme;
            _appState = appState;
            _deepLink = deepLink;
            _network = network;
            _sync = sync;
            _queue = queue;
            _api = api;
            _diagnostics = diagnostics;
            _logger = logger;
            _session = session;
            _auth = auth;
            _navigator = navigator;
            _pinning = pinning;
            _isDarkTheme = theme.IsDark;

            TestDeepLinkCommand = new Command(() =>
                _deepLink.Handle(new Uri($"studentapp://student/{DeepLinkStudentId}")));

            SyncNowCommand = new Command(async () =>
            {
                await _sync.SyncAsync();
                await RefreshSyncInfoAsync();
            });

            LogDemoCommand = new Command(() =>
            {
                _diagnostics.WriteSampleLogs();
                _logger.LogInformation("Приклади записів усіх рівнів додано в журнал");
            });

            UnobservedTaskCommand = new Command(async () => await _diagnostics.SimulateUnobservedTaskExceptionAsync());

            CrashCommand = new Command(async () =>
            {
                var confirmed = await Shell.Current.DisplayAlert(
                    "Штучний краш", "Застосунок аварійно завершиться. Продовжити?", "Так", "Ні");
                if (confirmed)
                    _diagnostics.SimulateCrash();
            });

            OpenUserManagementCommand = new Command(async () =>
            {
                if (!_session.IsInRole(UserRole.Administrator))
                {
                    _logger.LogWarning("Відмова в доступі до керування користувачами, роль {Role}", _session.CurrentRole);
                    await Shell.Current.DisplayAlert("Доступ заборонено", "Дія доступна лише адміністратору", "OK");
                    return;
                }
                await Shell.Current.GoToAsync("usermanagement");
            });

            LogoutCommand = new Command(() =>
            {
                _auth.Logout();
                _navigator.ShowLogin();
            });

            CheckPinningCommand = new Command(async () =>
            {
                var message = await _pinning.CheckAsync();
                await Shell.Current.DisplayAlert("Перевірка сертифіката", message, "OK");
            });

            // Коли синхронізація завершилась, оновлюємо інформацію на екрані
            _sync.SyncCompleted += (s, e) =>
                MainThread.BeginInvokeOnMainThread(async () => await RefreshSyncInfoAsync());

            Refresh();
        }

        private async Task ToggleBiometricAsync(bool enable)
        {
            if (enable)
            {
                var ok = await _auth.EnableBiometricAsync();
                if (!ok)
                    await Shell.Current.DisplayAlert("Біометрія",
                        "Не вдалося увімкнути біометричний вхід. Перевірте, що на пристрої налаштовано відбиток пальця або Face ID.", "OK");
            }
            else
            {
                _auth.DisableBiometric();
            }
            OnPropertyChanged(nameof(IsBiometricEnabled));
        }

        public void Refresh()
        {
            OnPropertyChanged(nameof(CurrentUserInfo));
            OnPropertyChanged(nameof(IsAdminPanelVisible));
            OnPropertyChanged(nameof(IsBiometricEnabled));

            SessionInfo =
                $"Початок сесії (UTC): {_appState.SessionStartedUtc:HH:mm:ss}\n" +
                $"Поточна сторінка: {_appState.CurrentPage}\n" +
                $"Згортань (Stopped): {_appState.BackgroundCount}\n" +
                $"Повернень (Resumed): {_appState.ResumeCount}";

            _ = RefreshSyncInfoAsync();
        }

        public async Task RefreshSyncInfoAsync()
        {
            var pending = await _queue.GetPendingCountAsync();
            SyncInfo =
                $"Мережа: {(_network.IsOnline ? "онлайн" : "офлайн")}\n" +
                $"Змін у черзі: {pending}\n" +
                $"Записів на сервері (заглушка): {_api.ServerCount}";
        }
    }
}