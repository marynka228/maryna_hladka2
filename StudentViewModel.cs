using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using maryna_hladka2.Models;
using maryna_hladka2.Services;

namespace maryna_hladka2.ViewModels
{
    public class StudentViewModel : INotifyPropertyChanged
    {
        private readonly Student _student = new();
        private readonly IAppStateService _appState;
        private readonly IStudentRepository _repository;
        private readonly ILogger<StudentViewModel> _logger;
        private readonly ISessionService _session;

        public string FullName
        {
            get => _student.FullName;
            set
            {
                if (_student.FullName != value)
                {
                    _student.FullName = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(Greeting));
                    (AddStudentCommand as RelayCommand)?.RaiseCanExecuteChanged();
                    SyncDraft();
                }
            }
        }

        public string Group
        {
            get => _student.Group;
            set
            {
                if (_student.Group != value)
                {
                    _student.Group = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(Greeting));
                    SyncDraft();
                }
            }
        }

        public double AverageScore
        {
            get => _student.AverageScore;
            set
            {
                if (_student.AverageScore != value)
                {
                    _student.AverageScore = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsHighAverage));
                    SyncDraft();
                }
            }
        }

        public string DocumentNumber
        {
            get => _student.DocumentNumber;
            set
            {
                if (_student.DocumentNumber != value)
                {
                    _student.DocumentNumber = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsHighAverage => AverageScore >= 4.0;

        public string Greeting => $"Студент: {FullName}, група {Group}";

        public ObservableCollection<Student> Students { get; } = new();

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set { if (_isBusy != value) { _isBusy = value; OnPropertyChanged(); } }
        }

        public ICommand AddStudentCommand { get; }
        public ICommand OpenDetailsCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand LoadCommand { get; }

        public StudentViewModel(IAppStateService appState, IStudentRepository repository, ILogger<StudentViewModel> logger, ISessionService session)
        {
            _appState = appState;
            _repository = repository;
            _logger = logger;
            _session = session;

            _student.FullName = _appState.Draft.FullName;
            _student.Group = _appState.Draft.Group;
            _student.AverageScore = _appState.Draft.AverageScore;

            AddStudentCommand = new RelayCommand(() => _ = AddStudentAsync(), CanAddStudent);
            OpenDetailsCommand = new Command<Student>(async (student) => await OpenDetailsAsync(student));
            DeleteCommand = new Command<Student>(async (student) => await DeleteAsync(student));
            LoadCommand = new Command(async () => await LoadAsync());
        }

        private async Task LoadAsync()
        {
            if (IsBusy) return;
            try
            {
                IsBusy = true;
                _logger.LogInformation("Завантаження списку студентів розпочато");
                var list = await _repository.GetAllAsync();
                Students.Clear();
                foreach (var s in list)
                    Students.Add(s);
                _logger.LogInformation("Список студентів завантажено, кількість: {Count}", list.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Помилка завантаження списку студентів");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task AddStudentAsync()
        {
            // ПІБ і номер документа в журнал не пишемо: це персональні дані
            _logger.LogInformation("Додавання студента, група {Group}, середній бал {Score:F2}", Group, AverageScore);

            var student = new Student
            {
                FullName = FullName,
                Group = Group,
                AverageScore = AverageScore,
                DocumentNumber = DocumentNumber
            };

            try
            {
                await _repository.SaveAsync(student);
                Students.Add(student);
                _logger.LogInformation("Студента додано, Id={Id}", student.Id);
            }
            catch (Exception ex)
            {
                // Без catch виняток у fire-and-forget Task лишився б непоміченим
                _logger.LogError(ex, "Не вдалося додати студента");
                return;
            }

            FullName = string.Empty;
            Group = string.Empty;
            AverageScore = 0;
            DocumentNumber = string.Empty;
        }

        private async Task DeleteAsync(Student? student)
        {
            // Перевірка ролі на рівні команди: приховати кнопку недостатньо, її легко обійти
            if (!_session.IsInRole(UserRole.Administrator))
            {
                _logger.LogWarning("Відмова в доступі: видалення студента, роль {Role}", _session.CurrentRole);
                await Shell.Current.DisplayAlert("Доступ заборонено",
                    "Видалення записів доступне лише адміністратору", "OK");
                return;
            }

            if (student is null)
            {
                _logger.LogWarning("Видалення без вибраного студента, операцію пропущено");
                return;
            }

            try
            {
                await _repository.DeleteAsync(student);
                Students.Remove(student);
                _logger.LogInformation("Студента видалено, Id={Id}", student.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не вдалося видалити студента Id={Id}", student.Id);
            }
        }

        private async Task OpenDetailsAsync(Student? student)
        {
            if (student is null) return;
            _logger.LogDebug("Відкриття деталей студента Id={Id}", student.Id);
            await Shell.Current.GoToAsync("studentdetail", new Dictionary<string, object>
            {
                { "SelectedStudent", student }
            });
        }

        private void SyncDraft()
        {
            _appState.Draft.FullName = _student.FullName;
            _appState.Draft.Group = _student.Group;
            _appState.Draft.AverageScore = _student.AverageScore;
        }

        private bool CanAddStudent() => !string.IsNullOrWhiteSpace(FullName);

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}