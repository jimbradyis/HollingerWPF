using System.Windows;

namespace HollingerWPF.Views
{
    public partial class ListInquiries : Window
    {
        public ListInquiries()
        {
            InitializeComponent();
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            // The "Save" button:
            // We simply set DialogResult = true, so the caller (EditCongress.xaml.cs)
            // can read the selected items from the ViewModel.
            this.DialogResult = true;
            this.Close();
        }
    }
}
