using HollingerWPF.ViewModels;
using System.Windows;

namespace HollingerWPF.Views
{
    public partial class LoginWindow : Window
    {
        private readonly LoginViewModel _viewModel;

        // Constructor injection:
        // The DI container will call this, passing in a LoginViewModel automatically.
        public LoginWindow(LoginViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel;
            DataContext = _viewModel;

            // Manually sync the masked PasswordBox with the VM:
            PasswordBox.Password = _viewModel.Password ?? string.Empty;
            // If you want to do the PasswordBox -> ViewModel syncing:
            PasswordBox.PasswordChanged += PasswordBox_PasswordChanged;
        }

        // If you prefer, you can inline this handler in the constructor as a lambda, but here it is separate:
        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // Only update the VM if ShowPassword is false, so we remain consistent with your existing logic
            if (!_viewModel.ShowPassword)
            {
                // Copy the plain text from PasswordBox into the VM's Password property
                _viewModel.Password = PasswordBox.Password;
            }
        }
    }
}
