using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using maryna_hladka2.Models;

namespace maryna_hladka2.Services
{
    // Читає файли app-YYYYMMDD.log, які пише Serilog, і розбирає їх на записи.
    public class LogReaderService : ILogReaderService
    {
        private static readonly Regex Header = new(
            @"^(?<ts>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3}) \[(?<lvl>[A-Z]{3})\] (?<rest>.*)$",
            RegexOptions.Compiled);

        private static readonly Dictionary<string, string> LevelNames = new()
        {
            ["VRB"] = "Verbose",
            ["DBG"] = "Debug",
            ["INF"] = "Information",
            ["WRN"] = "Warning",
            ["ERR"] = "Error",
            ["FTL"] = "Fatal"
        };

        public async Task<IReadOnlyList<LogEntry>> ReadLastAsync(int maxCount, string? level = null, CancellationToken ct = default)
        {
            var dir = AppLogging.LogDirectory;
            if (!Directory.Exists(dir))
                return Array.Empty<LogEntry>();

            // Імена файлів містять дату, тому сортування за назвою = сортування за часом
            var files = Directory.GetFiles(dir, AppLogging.FilePrefix + "*.log")
                .OrderByDescending(f => f, StringComparer.Ordinal);

            var result = new List<LogEntry>();
            foreach (var file in files)
            {
                var entries = await ParseFileAsync(file, ct);
                entries.Reverse();   // найновіші першими

                foreach (var entry in entries)
                {
                    if (level is not null && entry.Level != level)
                        continue;

                    result.Add(entry);
                    if (result.Count >= maxCount)
                        return result;
                }
            }
            return result;
        }

        private static async Task<List<LogEntry>> ParseFileAsync(string path, CancellationToken ct)
        {
            var entries = new List<LogEntry>();

            // Serilog тримає файл відкритим на запис, тому дозволяємо спільний доступ
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(fs, Encoding.UTF8);

            LogEntry? current = null;
            var details = new StringBuilder();

            void Flush()
            {
                if (current is null) return;
                current.Details = details.ToString();
                entries.Add(current);
                details.Clear();
            }

            string? line;
            while ((line = await reader.ReadLineAsync(ct)) is not null)
            {
                var m = Header.Match(line);
                if (m.Success)
                {
                    Flush();
                    current = CreateEntry(m);
                }
                else if (current is not null)
                {
                    details.AppendLine(line);   // продовження попереднього запису (stack trace)
                }
            }
            Flush();

            return entries;
        }

        private static LogEntry CreateEntry(Match m)
        {
            var code = m.Groups["lvl"].Value;
            var rest = m.Groups["rest"].Value;

            // rest = "SourceContext: повідомлення"
            var source = string.Empty;
            var message = rest;
            var idx = rest.IndexOf(": ", StringComparison.Ordinal);
            if (idx >= 0)
            {
                source = rest[..idx];
                message = rest[(idx + 2)..];
                var dot = source.LastIndexOf('.');
                if (dot >= 0) source = source[(dot + 1)..];   // лише ім'я класу
            }

            DateTime.TryParseExact(m.Groups["ts"].Value, "yyyy-MM-dd HH:mm:ss.fff",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var ts);

            return new LogEntry
            {
                Timestamp = ts,
                LevelCode = code,
                Level = LevelNames.TryGetValue(code, out var name) ? name : code,
                Source = source,
                Message = message
            };
        }
    }
}
