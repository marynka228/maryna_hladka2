namespace maryna_hladka2.Services
{
    // Допоміжні методи для демонстрації логування та обробки помилок
    public interface IDiagnosticsService
    {
        void WriteSampleLogs();
        Task SimulateUnobservedTaskExceptionAsync();
        void SimulateCrash();
    }
}
