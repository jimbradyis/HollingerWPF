using CommunityToolkit.Mvvm.ComponentModel;

namespace HollingerWPF.ViewModels
{
    /// <summary>
    /// ViewModel for AdminWindow. It receives AdminCongress, AdminInquiry, AdminArchivists
    /// so each can handle its own CRUD logic for their respective tabs.
    /// </summary>
    public partial class AdminViewModel : ObservableObject
    {
        // The title of the Admin window
        [ObservableProperty]
        private string title = "Admin Panel";

        // Domain-specific sub-ViewModels
        private readonly AdminCongress _adminCongress;
        private readonly AdminInquiry _adminInquiry;
        private readonly AdminArchivists _adminArchivists;

        // Constructor
        public AdminViewModel(AdminCongress adminCongress,
                              AdminInquiry adminInquiry,
                              AdminArchivists adminArchivists)
        {
            _adminCongress = adminCongress;
            _adminInquiry = adminInquiry;
            _adminArchivists = adminArchivists;
            // Title is already set to "Admin Panel" by the ObservableProperty above
        }

        /// <summary>
        /// Expose the AdminCongress sub-ViewModel to the XAML so it can bind to commands
        /// and properties like IsCongressGridVisible, CongressList, etc.
        /// </summary>
        public AdminCongress AdminCongress => _adminCongress;

        /// <summary>
        /// Expose the AdminInquiry sub-ViewModel if we need it in the Inquiry tab’s XAML
        /// or code-behind.
        /// </summary>
        public AdminInquiry AdminInquiry => _adminInquiry;

        /// <summary>
        /// Expose the AdminArchivists sub-ViewModel for the Archivists tab.
        /// </summary>
        public AdminArchivists AdminArchivists => _adminArchivists;
    }
}
