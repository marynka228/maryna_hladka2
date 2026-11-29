using maryna_hladka2.Models;

namespace maryna_hladka2.Services
{
    public interface ISessionService
    {
        bool IsAuthenticated { get; }
        string UserName { get; }
        UserRole? CurrentRole { get; }
        bool IsInRole(UserRole role);

        void SignIn(string userName, UserRole role);
        void SignOut();

        event EventHandler? SessionChanged;
    }
}
