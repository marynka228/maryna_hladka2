using Serilog;
using Serilog.Events;

namespace maryna_hladka2.Services
{
    // Єдине місце налаштування Serilog і глобальної обробки необроблених винятків.
    public static class AppLogging
    {
        public const string FilePrefix = "app-";

        // Той самий шаблон використовує і екран перегляду логів для парсингу рядків.
        // Формат рядка: 2026-11-29 12:00:00.123 [INF] SourceContext: повідомлення
        public const string OutputTemplate =
            "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}";

        public static string LogDirectory => Path.Combine(FileSystem.AppDataDirectory, "logs");

        public static Serilog.ILogger CreateLogger()
        {
            var config = new LoggerConfiguration()
#if DEBUG
                .MinimumLevel.Debug()          // у Debug-збірці бачимо все
#else
                .MinimumLevel.Information()    // у Release лишаємо Information і вище
#endif
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .WriteTo.Console(outputTemplate: OutputTemplate)
                .WriteTo.File(
                    Path.Combine(LogDirectory, FilePrefix + ".log"),
                    outputTemplate: OutputTemplate,
                    rollingInterval: RollingInterval.Day,   // щоденна ротація: app-20261129.log
                    retainedFileCountLimit: 7);             // зберігаємо не більше 7 файлів

#if DEBUG
            config = config.WriteTo.Debug(outputTemplate: OutputTemplate);   // вікно Output у Visual Studio
#endif
            return config.CreateLogger();
        }

        // Викликати один раз на старті, після того як Log.Logger налаштований.
        public static void RegisterGlobalExceptionHandlers()
        {
            // Виняток, який не зловив ніхто (будь-який потік). Після нього процес завершується.
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                var ex = e.ExceptionObject as Exception;
                Log.ForContext("SourceContext", "AppDomain")
                   .Fatal(ex, "Необроблений виняток у AppDomain (IsTerminating={IsTerminating})", e.IsTerminating);
            };

            // Виняток у Task, результат якого ніхто не очікував (await/Wait/Result).
            // Спрацьовує лише коли збирач сміття фіналізує такий Task.
            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                Log.ForContext("SourceContext", "TaskScheduler")
                   .Error(e.Exception, "Необроблений виняток у Task");
                e.SetObserved();
            };
        }
    }
}
