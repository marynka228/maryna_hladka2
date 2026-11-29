using maryna_hladka2.Models;

namespace maryna_hladka2.Services
{
    public interface ILogReaderService
    {
        // Повертає останні maxCount записів, найновіші першими.
        // level - повна назва рівня (Debug, Information, Warning, Error, Fatal) або null для всіх.
        Task<IReadOnlyList<LogEntry>> ReadLastAsync(int maxCount, string? level = null, CancellationToken ct = default);
    }
}
