// Views\AdminWindow.xaml.cs
using HollingerWPF.Models;
using HollingerWPF.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Controls;

namespace HollingerWPF.Views
{
    public partial class AdminWindow : Window
    {
        private AdminViewModel? _adminViewModel => DataContext as AdminViewModel;

        public AdminWindow()
        {
            InitializeComponent();
        }

        // 1) Runs after the Window is loaded:
        private async void AdminWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // If DataContext is AdminViewModel, load the Congress list automatically:
            if (_adminViewModel != null)
            {
                await _adminViewModel.AdminCongress.DisplayCongressAsync();
            }
        }

        // 2) NEW VERSION of Edit button
        // Summarized version in AdminWindow.cs
        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is Congress congressRow)
            {
                var sp = ((App)Application.Current).Services;
                var editWindow = sp.GetRequiredService<EditCongress>();
                var editVM = sp.GetRequiredService<EditCongressViewModel>();

                editWindow.DataContext = editVM;
                editVM.SetWindow(editWindow);
               editVM.LoadCongress(congressRow);

                bool? result = editWindow.ShowDialog();
                if (result == true)
                {
                    // Refresh your DataGrid, etc.
                }
            }
        }


        // 3) RowEditEnding remains for *other* reasons, but might not be used now
        private async void dgCongress_RowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
        {
            // If you no longer allow inline editing, you can remove or ignore this.
            // Or you can keep it if you still want to handle newly added rows, etc.
            if (e.EditAction == DataGridEditAction.Commit && e.Row.Item is Congress changedRow)
            {
                // Save changes to DB:
                if (_adminViewModel != null)
                {
                    await _adminViewModel.AdminCongress.SaveCongressAsync(changedRow);
                }
            }
        }

        // 4) The button to add new Congress:
        private async void btnAddCongress_Click(object sender, RoutedEventArgs e)
        {
            if (_adminViewModel != null)
            {
                _adminViewModel.AdminCongress.IsCongressGridVisible = true;
            }

            var sp = ((App)Application.Current).Services;
            var addCongWindow = sp.GetRequiredService<AddCongress>();
            var addCongVM = sp.GetRequiredService<AddCongressViewModel>();

            addCongWindow.DataContext = addCongVM;
            addCongVM.SetWindow(addCongWindow);

            bool? result = addCongWindow.ShowDialog();
            if (result == true)
            {
                // After adding, refresh the grid
                await _adminViewModel!.AdminCongress.DisplayCongressAsync();
            }
        }
    }
}
