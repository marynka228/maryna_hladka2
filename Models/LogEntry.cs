using System.Globalization;

namespace maryna_hladka2.Models
{
    // Один запис журналу, розібраний з рядка файлу Serilog
    public class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public string LevelCode { get; set; } = string.Empty;   // INF, WRN, ERR ...
        public string Level { get; set; } = string.Empty;       // Information, Warning, Error ...
        public string Source { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;     // стек виклику, якщо є

        public string TimestampText => Timestamp.ToString("dd.MM HH:mm:ss.fff", CultureInfo.InvariantCulture);
        public bool HasDetails => !string.IsNullOrWhiteSpace(Details);

        public Color LevelColor => LevelCode switch
        {
            "FTL" => Colors.DarkRed,
            "ERR" => Colors.Red,
            "WRN" => Colors.Orange,
            "INF" => Colors.DodgerBlue,
            _ => Colors.Gray
        };

        // Текстовий вигляд для звіту про помилку
        public string ToPlainText()
        {
            var line = $"{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{LevelCode}] {Source}: {Message}";
            return HasDetails ? line + Environment.NewLine + Details.TrimEnd() : line;
        }
    }
}
