using System.Windows;
using HollingerWPF.ViewModels;

namespace HollingerWPF.Views
{
    public partial class AddCongress : Window
    {
        public AddCongress()
        {
            InitializeComponent();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            // The user does not want to save anything
            this.DialogResult = false;
        }

        /// <summary>
        /// When the window is fully loaded, we explicitly run the Fillin command
        /// so that the text fields are populated automatically.
        /// </summary>
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (this.DataContext is AddCongressViewModel vm)
            {
                // Option 1: Execute the command
                vm.FillinCommand.Execute(null);

                // Option 2: Or call the method directly if it's public:
                // await vm.FillinAsync(); // if it's an async method
            }
        }
    }
}
