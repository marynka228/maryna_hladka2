using Microsoft.Extensions.Logging;
using maryna_hladka2.Models;

namespace maryna_hladka2.Services
{
    // Стан поточної сесії. Singleton: одна сесія на весь застосунок.
    public class SessionService : ISessionService
    {
        private readonly ILogger<SessionService> _logger;

        public SessionService(ILogger<SessionService> logger) => _logger = logger;

        public bool IsAuthenticated => CurrentRole.HasValue;
        public string UserName { get; private set; } = string.Empty;
        public UserRole? CurrentRole { get; private set; }

        public event EventHandler? SessionChanged;

        public bool IsInRole(UserRole role) => CurrentRole == role;

        public void SignIn(string userName, UserRole role)
        {
            UserName = userName;
            CurrentRole = role;
            _logger.LogInformation("Сесію розпочато, роль {Role}", role);
            SessionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SignOut()
        {
            _logger.LogInformation("Сесію завершено, роль {Role}", CurrentRole);
            UserName = string.Empty;
            CurrentRole = null;
            SessionChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
