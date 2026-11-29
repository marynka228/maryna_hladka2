using maryna_hladka2.Models;

namespace maryna_hladka2.Services
{
    public interface IUserDirectory
    {
        IReadOnlyList<UserAccount> GetUsers();
    }

    // Заглушка: у справжньому застосунку список приходив би із захищеного API
    public class FakeUserDirectory : IUserDirectory
    {
        public IReadOnlyList<UserAccount> GetUsers() =>
            DemoUsers.All.Select(u => new UserAccount(u.Login, u.DisplayName, u.Role)).ToList();
    }
}
