using HollingerWPF.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using CommunityToolkit.Mvvm.Input;
using System.Threading.Tasks;
using System;

namespace HollingerWPF.Views
{
    public partial class DashWindow : Window
    {
        public DashWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// When the window finishes loading, we call LoadDataAsync() on the DashViewModel
        /// to populate the Congresses, Archivists, and the DataGrid rows.
        /// </summary>
        private async void DashWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is DashViewModel dashViewModel)
            {
                await dashViewModel.LoadDataAsync();
            }
        }

        // ==============================================================
        // Below are the existing context-menu click handlers and the
        // "New Hollinger Box" command. They remain unchanged except that
        // they rely on your existing code. The numeric cell clicks
        // now go through ShowBoxListCommand in DashViewModel.
        // ==============================================================

        [RelayCommand]
        private async Task NewHollingerBoxAsync()
        {
            if (DataContext is DashViewModel vm)
            {
                if (vm.SelectAll || vm.SelectedCongress == null)
                {
                    MessageBox.Show("Please select a single Congress first (uncheck Select All).");
                    return;
                }

                int congressId = vm.SelectedCongress.Id;
                var sp = ((App)Application.Current).Services;
                var labelPickerVm = sp.GetRequiredService<InquiryLabelPickerViewModel>();
                await labelPickerVm.LoadLabelsAsync(congressId);

                var pickerWindow = sp.GetRequiredService<InquiryLabelPickerWindow>();
                pickerWindow.DataContext = labelPickerVm;
                pickerWindow.Owner = this;

                bool? result = pickerWindow.ShowDialog();
                if (result != true) return;  // user canceled
                if (labelPickerVm.SelectedItem == null) return;

                int chosenIcId = labelPickerVm.SelectedItem.InquiryCongressId;
                var boxViewModel = sp.GetRequiredService<HollingerBoxViewModel>();
                boxViewModel.SetArchivist(vm.CurrentArchivist);

                // Actually load the Hollinger boxes (and create the new one).
                await boxViewModel.LoadBoxesForInquiryCongressAsync(chosenIcId, createNew: true);

                var boxWindow = sp.GetRequiredService<HollingerBoxWindow>();
                boxWindow.DataContext = boxViewModel;
                boxWindow.Owner = this;
                boxWindow.ShowDialog();   // user does editing, then closes

                // Refresh dash after new box creation
                await vm.LoadDataAsync();
            }
        }

        private void MenuItem_AddInquiry_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is DashViewModel vm)
            {
                if (vm.SelectAll || vm.SelectedCongress == null)
                {
                    MessageBox.Show("Please select a single Congress first (uncheck Select All).");
                    return;
                }
                MessageBox.Show("Future Inquiry Window");
            }
        }

        private void MenuItem_Reports_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is DashViewModel vm)
            {
                if (vm.SelectAll || vm.SelectedCongress == null)
                {
                    MessageBox.Show("Please select a single Congress first (uncheck Select All).");
                    return;
                }
                MessageBox.Show("Future Report Window");
            }
        }

        private void MenuItem_ManageCongress_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Future Manage Congress Window");
        }
    }
}
