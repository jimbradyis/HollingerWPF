using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using System.Windows;
using HollingerWPF.Models;
using HollingerWPF.ViewModels;
using HollingerWPF.Views;

namespace HollingerWPF
{
    public partial class App : Application
    {
        private IHost? _host;
        public IServiceProvider Services =>
            _host?.Services ?? throw new InvalidOperationException("Host not built yet.");

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Catch unhandled UI exceptions:
            this.DispatcherUnhandledException += (sender, args) =>
            {
                MessageBox.Show(
                    $"Unhandled exception: {args.Exception.Message}\n\n{args.Exception}",
                    "UI Crash",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                // args.Handled = true; // if you want the app NOT to close automatically
            };

            // 1. Create HostBuilder
            _host = Host.CreateDefaultBuilder()
                .ConfigureAppConfiguration((context, config) =>
                {
                    // 2. Manually add appsettings.json if needed
                    // config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
                    config.AddJsonFile("C:\\Login\\HollingerSettings.json", optional: false, reloadOnChange: true);
                })
                .ConfigureServices((context, services) =>
                {
                    // 3. Register DbContext
                    string? connString = context.Configuration.GetConnectionString("SqliteConnection");
                    services.AddDbContext<EthicsXpDataContext>(options =>
                    {
                        options.UseSqlite(connString);
                    });

                    // 4. Register your ViewModels and Windows for DI
                    services.AddTransient<LoginViewModel>();
                    services.AddTransient<DashViewModel>();
                    services.AddTransient<HollingerBoxViewModel>();

                    // Windows
                    services.AddTransient<LoginWindow>();
                    services.AddTransient<DashWindow>();
                    services.AddTransient<HollingerBoxWindow>();

                    services.AddTransient<InquiryLabelPickerViewModel>();
                    services.AddTransient<InquiryLabelPickerWindow>();

                    services.AddTransient<LabelInventoryViewModel>();
                    services.AddTransient<LabelInventoryWindow>();

                    // ADD THESE:
                    services.AddTransient<AdminCongress>();
                    services.AddTransient<AdminInquiry>();
                    services.AddTransient<AdminArchivists>();

                    // Register AdminViewModel AFTER we’ve registered its dependencies:
                    services.AddTransient<AdminViewModel>();
                    services.AddTransient<AdminWindow>();

                    services.AddTransient<AddCongressViewModel>();
                    services.AddTransient<AddCongress>();

                    services.AddTransient<EditCongressViewModel>();
                    services.AddTransient <EditCongress> ();
                    // ListInquiries
                    services.AddTransient<ListInquiriesViewModel>();
                    services.AddTransient<ListInquiries>();
                })
                .Build();

            // 5. Resolve and show your LoginWindow
            var loginWindow = _host.Services.GetRequiredService<LoginWindow>();
            loginWindow.Show();
        }
    }
}
