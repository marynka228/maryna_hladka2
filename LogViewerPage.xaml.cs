using maryna_hladka2.ViewModels;

namespace maryna_hladka2.Views
{
    public partial class LogViewerPage : ContentPage
    {
        private readonly LogViewerViewModel _vm;

        public LogViewerPage(LogViewerViewModel vm)
        {
            InitializeComponent();
            _vm = vm;
            BindingContext = _vm;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _vm.LoadAsync();   // щоразу оновлюємо при відкритті вкладки
        }
    }
}
