using System.Windows;
using System.Windows.Input; // for MouseButtonEventArgs
using HollingerWPF.ViewModels;

namespace HollingerWPF.Views
{
    public partial class InquiryLabelPickerWindow : Window
    {
        public InquiryLabelPickerWindow()
        {
            InitializeComponent();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            // If user double-clicked in blank space or somewhere invalid, skip
            if (DataContext is InquiryLabelPickerViewModel vm)
            {
                if (vm.SelectedItem == null)
                {
                    MessageBox.Show("Please select a label by double-clicking a row.");
                    return;
                }
                // They double-clicked a valid row => close as if OK was clicked
                DialogResult = true;
                Close();
            }
        }
    }
}
