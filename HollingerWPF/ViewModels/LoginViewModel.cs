using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HollingerWPF.Models;
using System.Threading.Tasks;
using System.Windows;
using System.Configuration;
using System.Text;
using Microsoft.EntityFrameworkCore;
using HollingerWPF.Views;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace HollingerWPF.ViewModels
{
    public partial class LoginViewModel : ObservableObject
    {
        private readonly EthicsXpDataContext _context;

        [ObservableProperty]
        private string? archivistLogin;

        [ObservableProperty]
        private string? password;

        [ObservableProperty]
        private string? errorMessage;

        [ObservableProperty]
        private bool showPassword;

        [ObservableProperty]
        private bool rememberMe;

        partial void OnShowPasswordChanged(bool value)
        {
            if (value)
            {
                Password = Password;
            }
        }

        private readonly IServiceProvider _serviceProvider;

        public LoginViewModel(EthicsXpDataContext context, IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(serviceProvider);
            _context = context;
            _serviceProvider = serviceProvider;
            LoadSavedCredentials();
        }

        private void LoadSavedCredentials()
        {
            var savedUsername = Properties.Settings.Default.SavedUserName;
            var savedPassword = Properties.Settings.Default.SavedPassword;

            if (!string.IsNullOrEmpty(savedUsername) && !string.IsNullOrEmpty(savedPassword))
            {
                try
                {
                    var decryptedPassword = DecryptString(savedPassword);
                    ArchivistLogin = savedUsername;
                    Password = decryptedPassword;
                    RememberMe = true;
                }
                catch
                {
                    ClearSavedCredentials();
                }
            }
        }

        private void SaveCredentials()
        {
            if (RememberMe && !string.IsNullOrEmpty(ArchivistLogin) && !string.IsNullOrEmpty(Password))
            {
                Properties.Settings.Default.SavedUserName = ArchivistLogin;
                Properties.Settings.Default.SavedPassword = EncryptString(Password);
                Properties.Settings.Default.Save();
            }
            else
            {
                ClearSavedCredentials();
            }
        }

        private void ClearSavedCredentials()
        {
            Properties.Settings.Default.SavedUserName = string.Empty;
            Properties.Settings.Default.SavedPassword = string.Empty;
            Properties.Settings.Default.Save();
        }

        private string EncryptString(string text)
        {
            byte[] data = Encoding.UTF8.GetBytes(text);
            return Convert.ToBase64String(data);
        }

        private string DecryptString(string text)
        {
            byte[] data = Convert.FromBase64String(text);
            return Encoding.UTF8.GetString(data);
        }

        [RelayCommand]
        private async Task LoginAsync()
        {
            if (string.IsNullOrEmpty(ArchivistLogin) || string.IsNullOrEmpty(Password))
            {
                ErrorMessage = "Please enter both username and password";
                return;
            }

            var archivist = await _context.Archivists
                .FirstOrDefaultAsync(a => a.ArchivistLogin == ArchivistLogin &&
                                          a.Password == Password);

            if (archivist == null)
            {
                ErrorMessage = "Invalid login credentials";
                return;
            }

            SaveCredentials();

            // archivist.LoggedIn = true; LoggedIn not needed for now and probubly never will be
            await _context.SaveChangesAsync();

            var dashViewModel = _serviceProvider.GetRequiredService<DashViewModel>();
            // Initialize archivist info before showing the window
            dashViewModel.Initialize(archivist);

            var dashWindow = _serviceProvider.GetRequiredService<DashWindow>();
            dashWindow.DataContext = dashViewModel;
            dashWindow.Show();
            // Make DashWindow the new "main" window 
            Application.Current.MainWindow = dashWindow;

            foreach (Window window in Application.Current.Windows)
            {
                if (window.DataContext == this)
                {
                    window.Close();
                    break;
                }
            }
        }
    }
}
