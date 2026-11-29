using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using maryna_hladka2.Models;
using maryna_hladka2.Services;

namespace maryna_hladka2.ViewModels
{
    public class UserManagementViewModel : ObservableObject
    {
        private readonly ISessionService _session;
        private readonly IUserDirectory _directory;
        private readonly ILogger<UserManagementViewModel> _logger;

        public ObservableCollection<UserAccount> Users { get; } = new();

        public UserManagementViewModel(ISessionService session, IUserDirectory directory, ILogger<UserManagementViewModel> logger)
        {
            _session = session;
            _directory = directory;
            _logger = logger;
        }

        public async Task LoadAsync()
        {
            // Другий рівень захисту: навіть якщо кнопку було показано помилково або сюди перейшли за маршрутом
            if (!_session.IsInRole(UserRole.Administrator))
            {
                _logger.LogWarning("Відмова в доступі до керування користувачами, роль {Role}", _session.CurrentRole);
                await Shell.Current.DisplayAlert("Доступ заборонено", "Ця сторінка доступна лише адміністратору", "OK");
                await Shell.Current.GoToAsync("..");
                return;
            }

            Users.Clear();
            foreach (var user in _directory.GetUsers())
                Users.Add(user);

            _logger.LogInformation("Відкрито керування користувачами, акаунтів: {Count}", Users.Count);
        }
    }
}
