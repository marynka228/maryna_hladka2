using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using maryna_hladka2.Models;
using maryna_hladka2.Services;

namespace maryna_hladka2.ViewModels
{
    public class StudentDetailViewModel : IQueryAttributable, INotifyPropertyChanged
    {
        private readonly IStudentRepository _repository;
        private readonly ILogger<StudentDetailViewModel> _logger;
        private Student? _originalStudent;

        private string _fullName = string.Empty;
        public string FullName
        {
            get => _fullName;
            set { if (_fullName != value) { _fullName = value; OnPropertyChanged(); } }
        }

        private string _group = string.Empty;
        public string Group
        {
            get => _group;
            set { if (_group != value) { _group = value; OnPropertyChanged(); } }
        }

        private double _averageScore;
        public double AverageScore
        {
            get => _averageScore;
            set { if (_averageScore != value) { _averageScore = value; OnPropertyChanged(); } }
        }

        private string _documentNumber = string.Empty;
        public string DocumentNumber
        {
            get => _documentNumber;
            set { if (_documentNumber != value) { _documentNumber = value; OnPropertyChanged(); } }
        }

        // Те, що реально лежить у БД (для демонстрації шифрування у звіті)
        private string _storedEncrypted = string.Empty;
        public string StoredEncrypted
        {
            get => _storedEncrypted;
            set { if (_storedEncrypted != value) { _storedEncrypted = value; OnPropertyChanged(); } }
        }

        public ICommand GoBackCommand { get; }
        public ICommand SaveCommand { get; }

        public StudentDetailViewModel(IStudentRepository repository, ILogger<StudentDetailViewModel> logger)
        {
            _repository = repository;
            _logger = logger;
            GoBackCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
            SaveCommand = new Command(async () => await SaveAsync());
        }

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("SelectedStudent", out var value) && value is Student student)
            {
                _originalStudent = student;
                _logger.LogDebug("Відкрито картку студента Id={Id}", student.Id);
                FullName = student.FullName;
                Group = student.Group;
                AverageScore = student.AverageScore;
                DocumentNumber = student.DocumentNumber;
                StoredEncrypted = string.IsNullOrEmpty(student.DocumentNumberEncrypted)
                    ? "(порожньо)"
                    : student.DocumentNumberEncrypted;
            }
        }

        private async Task SaveAsync()
        {
            if (_originalStudent is null)
            {
                _logger.LogWarning("Збереження картки без вибраного студента");
                return;
            }

            _originalStudent.FullName = FullName;
            _originalStudent.Group = Group;
            _originalStudent.AverageScore = AverageScore;
            _originalStudent.DocumentNumber = DocumentNumber;

            try
            {
                await _repository.SaveAsync(_originalStudent);
                _logger.LogInformation("Картку студента Id={Id} збережено", _originalStudent.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не вдалося зберегти картку студента Id={Id}", _originalStudent.Id);
                return;   // лишаємося на сторінці, щоб користувач не втратив введене
            }

            await Shell.Current.GoToAsync("..");
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}