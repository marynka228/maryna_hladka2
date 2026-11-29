using Microsoft.Extensions.Logging;
using Serilog;
using maryna_hladka2.Services;
using maryna_hladka2.ViewModels;
using maryna_hladka2.Views;

namespace maryna_hladka2
{
    public static class MauiProgram
    {
        // DSN із панелі Sentry: Project Settings -> Client Keys (DSN).
        // Поки порожній - збір крашів вимкнений, застосунок працює як раніше.
        private const string SentryDsn = "";

        public static MauiApp CreateMauiApp()
        {
            // 1. Логер і глобальні обробники - якомога раніше, щоб не пропустити помилки старту
            Log.Logger = AppLogging.CreateLogger();
            AppLogging.RegisterGlobalExceptionHandlers();

            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseSentry(options =>
                {
                    options.Dsn = SentryDsn;
                    options.SendDefaultPii = false;   // не надсилаємо персональні дані (IP, ім'я користувача)
#if DEBUG
                    options.Environment = "debug";
#else
                    options.Environment = "production";
#endif
                })
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            // 2. Serilog як провайдер ILogger. Мінімальний рівень MEL знижуємо до Trace,
            //    інакше Debug-повідомлення відсікаються ще до Serilog (за замовчуванням - Information).
            builder.Logging.SetMinimumLevel(LogLevel.Trace);
            builder.Logging.AddSerilog(Log.Logger, dispose: true);

            builder.Services.AddSingleton<IAppStateService, AppStateService>();
            builder.Services.AddSingleton<IThemeService, ThemeService>();
            builder.Services.AddSingleton<IDeepLinkService, DeepLinkService>();

            // Один екземпляр репозиторію, доступний під двома інтерфейсами
            builder.Services.AddSingleton<IEncryptionService, EncryptionService>();
            builder.Services.AddSingleton<StudentRepository>();
            builder.Services.AddSingleton<IStudentRepository>(sp => sp.GetRequiredService<StudentRepository>());
            builder.Services.AddSingleton<ISyncQueueStore>(sp => sp.GetRequiredService<StudentRepository>());

            builder.Services.AddSingleton<INetworkService, NetworkService>();
            builder.Services.AddSingleton<ISyncApi, FakeSyncApi>();
            builder.Services.AddSingleton<ISyncService, SyncService>();

            // Лабораторна 6: автентифікація, ролі, безпека
            builder.Services.AddSingleton<ISessionService, SessionService>();
            builder.Services.AddSingleton<IBiometricService, BiometricService>();
            builder.Services.AddSingleton<PinnedHttpClientFactory>();
            if (SecurityConfig.UseFakeApi)
                builder.Services.AddSingleton<IAuthApi, FakeAuthApi>();
            else
                builder.Services.AddSingleton<IAuthApi, HttpAuthApi>();
            builder.Services.AddSingleton<IAuthService, AuthService>();
            builder.Services.AddSingleton<IUserDirectory, FakeUserDirectory>();
            builder.Services.AddSingleton<IAppNavigator, AppNavigator>();

            builder.Services.AddSingleton<ILogReaderService, LogReaderService>();
            builder.Services.AddSingleton<IDiagnosticsService, DiagnosticsService>();

            builder.Services.AddTransient<StudentViewModel>();
            builder.Services.AddTransient<StudentDetailViewModel>();
            builder.Services.AddTransient<SettingsViewModel>();
            builder.Services.AddTransient<LogViewerViewModel>();
            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<UserManagementViewModel>();
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<StudentDetailPage>();
            builder.Services.AddTransient<SettingsPage>();
            builder.Services.AddTransient<LogViewerPage>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<UserManagementPage>();

            return builder.Build();
        }
    }
}
