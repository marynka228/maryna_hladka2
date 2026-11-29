namespace maryna_hladka2.Models
{
    public enum UserRole
    {
        Dispatcher,       // диспетчер: перегляд, додавання, редагування
        Administrator     // адміністратор: усе, що диспетчер, плюс видалення і керування користувачами
    }

    public static class UserRoleExtensions
    {
        public static string ToDisplayName(this UserRole role) => role switch
        {
            UserRole.Administrator => "Адміністратор",
            UserRole.Dispatcher => "Диспетчер",
            _ => role.ToString()
        };
    }
}
