using maryna_hladka2.Models;

namespace maryna_hladka2.Services
{
    // Демо-акаунти для заглушки сервера. У справжньому застосунку паролів на клієнті немає взагалі.
    public record DemoUser(string Login, string Password, string DisplayName, UserRole Role);

    public static class DemoUsers
    {
        public static readonly DemoUser[] All =
        {
            new("admin", "asgard0202", "Марина Адмін", UserRole.Administrator),
            new("dispatcher", "Disp123!", "Диспетчер", UserRole.Dispatcher)
        };
    }
}
