namespace maryna_hladka2
{
    public partial class AppShell : Shell
    {
        private static bool _routesRegistered;

        public AppShell()
        {
            InitializeComponent();

            // AppShell створюється заново після кожного входу, а маршрути можна реєструвати лише один раз
            if (!_routesRegistered)
            {
                Routing.RegisterRoute("studentdetail", typeof(StudentDetailPage));
                Routing.RegisterRoute("usermanagement", typeof(Views.UserManagementPage));
                _routesRegistered = true;
            }
        }
    }
}
