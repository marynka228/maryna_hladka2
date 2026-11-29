using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using maryna_hladka2.Models;
using maryna_hladka2.Services;

namespace maryna_hladka2.ViewModels
{
    public class LogViewerViewModel : ObservableObject
    {
        private const string AllLevels = "Усі";

        private readonly ILogReaderService _reader;
        private readonly ILogger<LogViewerViewModel> _logger;
        private int _loadVersion;

        public ObservableCollection<LogEntry> Entries { get; } = new();

        public IReadOnlyList<string> Levels { get; } =
            new[] { AllLevels, "Debug", "Information", "Warning", "Error", "Fatal" };

        public IReadOnlyList<int> CountOptions { get; } = new[] { 50, 100, 200, 500 };

        private string _selectedLevel = AllLevels;
        public string SelectedLevel
        {
            get => _selectedLevel;
            set { if (SetProperty(ref _selectedLevel, value)) _ = LoadAsync(); }
        }

        private int _selectedCount = 100;
        public int SelectedCount
        {
            get => _selectedCount;
            set { if (SetProperty(ref _selectedCount, value)) _ = LoadAsync(); }
        }

        private string _statusText = string.Empty;
        public string StatusText
        {
            get => _statusText;
            private set => SetProperty(ref _statusText, value);
        }

        public IAsyncRelayCommand RefreshCommand { get; }
        public IAsyncRelayCommand SendReportCommand { get; }

        public LogViewerViewModel(ILogReaderService reader, ILogger<LogViewerViewModel> logger)
        {
            _reader = reader;
            _logger = logger;
            RefreshCommand = new AsyncRelayCommand(LoadAsync);
            SendReportCommand = new AsyncRelayCommand(SendReportAsync);
        }

        public async Task LoadAsync()
        {
            var version = ++_loadVersion;
            try
            {
                var level = SelectedLevel == AllLevels ? null : SelectedLevel;
                var list = await _reader.ReadLastAsync(SelectedCount, level);

                if (version != _loadVersion) return;   // з'явився новіший запит, цей застарів

                Entries.Clear();
                foreach (var e in list)
                    Entries.Add(e);

                StatusText = $"Показано записів: {list.Count} (рівень: {SelectedLevel}, найновіші зверху)";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не вдалося прочитати журнал");
                StatusText = "Не вдалося прочитати журнал";
            }
        }

        // Ручний звіт про помилку: інформація про пристрій + останні записи журналу
        private async Task SendReportAsync()
        {
            try
            {
                var recent = await _reader.ReadLastAsync(50);

                var sb = new StringBuilder();
                sb.AppendLine("=== Звіт про помилку ===");
                sb.AppendLine($"Застосунок: {AppInfo.Name} {AppInfo.VersionString} (збірка {AppInfo.BuildString})");
                sb.AppendLine($"Пристрій: {DeviceInfo.Manufacturer} {DeviceInfo.Model}");
                sb.AppendLine($"ОС: {DeviceInfo.Platform} {DeviceInfo.VersionString}");
                sb.AppendLine($"Час (UTC): {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}");
                sb.AppendLine();
                sb.AppendLine("--- Останні записи журналу (від старих до нових) ---");
                foreach (var e in recent.Reverse())
                    sb.AppendLine(e.ToPlainText());

                _logger.LogInformation("Користувач формує звіт про помилку, записів журналу: {Count}", recent.Count);

                await Share.Default.RequestAsync(new ShareTextRequest
                {
                    Title = "Звіт про помилку",
                    Text = sb.ToString()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Не вдалося сформувати звіт про помилку");
            }
        }
    }
}
