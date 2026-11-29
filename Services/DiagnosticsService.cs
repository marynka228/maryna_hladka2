using Microsoft.Extensions.Logging;

namespace maryna_hladka2.Services
{
    public class DiagnosticsService : IDiagnosticsService
    {
        private readonly ILogger<DiagnosticsService> _logger;

        public DiagnosticsService(ILogger<DiagnosticsService> logger) => _logger = logger;

        // Записи всіх основних рівнів - для фрагмента журналу у звіті
        public void WriteSampleLogs()
        {
            _logger.LogTrace("Приклад Trace (у файл не потрапить, мінімум - Debug)");
            _logger.LogDebug("Приклад Debug: деталі для розробника");
            _logger.LogInformation("Приклад Information: звичайна подія");
            _logger.LogWarning("Приклад Warning: щось підозріле, але працюємо далі");
            _logger.LogError(new InvalidOperationException("Тестова помилка"), "Приклад Error: операція не вдалась");
            _logger.LogCritical("Приклад Critical: критичний збій");
        }

        // Task кидає виняток, на нього ніхто не робить await. Подія UnobservedTaskException
        // виникає лише після фіналізації такого Task, тому примусово запускаємо збирач сміття.
        public async Task SimulateUnobservedTaskExceptionAsync()
        {
            _logger.LogInformation("Запуск фонової задачі, яка кине виняток, без await");
            _ = Task.Run(ThrowInBackground);

            await Task.Delay(300);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            await Task.Delay(300);

            _logger.LogInformation("Збирач сміття відпрацював, дивіться запис від TaskScheduler у журналі");
        }

        // Реальний необроблений виняток у головному потоці: застосунок аварійно завершиться
        public void SimulateCrash()
        {
            _logger.LogWarning("Користувач запустив штучний краш");
            MainThread.BeginInvokeOnMainThread(() =>
                throw new InvalidOperationException("Штучний краш для перевірки збору крашів"));
        }

        private static void ThrowInBackground() =>
            throw new InvalidOperationException("Змодельований необроблений виняток у фоновій задачі");
    }
}
