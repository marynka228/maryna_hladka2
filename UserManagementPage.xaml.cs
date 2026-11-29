using maryna_hladka2.ViewModels;

namespace maryna_hladka2.Views
{
    public partial class UserManagementPage : ContentPage
    {
        private readonly UserManagementViewModel _vm;

        public UserManagementPage(UserManagementViewModel vm)
        {
            InitializeComponent();
            _vm = vm;
            BindingContext = _vm;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _vm.LoadAsync();
        }
    }
}
