using Android.App;
using Android.Runtime;

namespace maryna_hladka2
{
    [Application]
    public class MainApplication : MauiApplication
    {
        public MainApplication(IntPtr handle, JniHandleOwnership ownership)
            : base(handle, ownership)
        {
            // Платформо-специфічні винятки Android (потрапляють сюди раніше, ніж в AppDomain).
            // Serilog.Log викликаємо повним ім'ям, щоб не плутати з Android.Util.Log.
            AndroidEnvironment.UnhandledExceptionRaiser += (s, e) =>
            {
                Serilog.Log.ForContext("SourceContext", "AndroidEnvironment")
                    .Fatal(e.Exception, "Необроблений виняток Android (UnhandledExceptionRaiser)");
                e.Handled = false;   // не гасимо виняток: нехай система завершить застосунок
            };
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    }
}
