using maryna_hladka2.Views;

namespace maryna_hladka2.Services
{
    public class AppNavigator : IAppNavigator
    {
        private readonly IServiceProvider _services;

        public AppNavigator(IServiceProvider services) => _services = services;

        public Page CreateLoginPage() => _services.GetRequiredService<LoginPage>();

        public void ShowLogin() => SetRoot(CreateLoginPage);

        public void ShowMain() => SetRoot(() => new AppShell());

        private static void SetRoot(Func<Page> create)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                var window = Application.Current?.Windows.FirstOrDefault();
                if (window is not null)
                    window.Page = create();
            });
        }
    }
}
