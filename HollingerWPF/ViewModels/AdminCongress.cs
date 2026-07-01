using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HollingerWPF.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows; // for MessageBox (optional)

namespace HollingerWPF.ViewModels
{
    /// <summary>
    /// Handles logic related to managing the Congress data in the Admin panel (Congress tab).
    /// </summary>
    public partial class AdminCongress : ObservableObject
    {
        private readonly EthicsXpDataContext _context;

        /// <summary>
        /// Holds the list of Congress records displayed in the DataGrid.
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<Congress> congressList = new();

        /// <summary>
        /// Controls whether the Congress DataGrid is visible or collapsed.
        /// We'll bind this to the DataGrid's Visibility using a converter.
        /// </summary>
        [ObservableProperty]
        private bool isCongressGridVisible;

        public AdminCongress(EthicsXpDataContext context)
        {
            _context = context;
        }

        // --------------------------------------------------------------------
        //  Commands
        // --------------------------------------------------------------------

        /// <summary>
        /// Command bound to the btnDisplayCongress. 
        /// Fetches rows from the Congress table, sorted descending by CongressNo,
        /// then shows the DataGrid.
        /// </summary>
        [RelayCommand]
        public async Task DisplayCongressAsync()
        {
            // 1) Load from DB, sorted by CongressNo descending
            var list = await _context.Congresses
                .OrderByDescending(c => c.CongressNo)
                .ToListAsync();

            // 2) Populate our ObservableCollection
            CongressList = new ObservableCollection<Congress>(list);

            // 3) Show the grid
            IsCongressGridVisible = true;
        }

        /// <summary>
        /// Placeholder for the btnDisplayInquiryCongress. For now, it just shows a message.
        /// You will add your own Inquiry logic here later.
        /// </summary>
        [RelayCommand]
        private void DisplayInquiryCongress()
        {
            MessageBox.Show("Will display InquiryCongress data here (future logic).");
        }

        // --------------------------------------------------------------------
        //  Row Edit / Save
        // --------------------------------------------------------------------

        /// <summary>
        /// Persists changes to a single Congress row in the database.
        /// Called by the AdminWindow when the user finishes row editing
        /// and chooses "Yes" to save changes.
        /// </summary>
        public async Task SaveCongressAsync(Congress changedRow)
        {
            // If changedRow is already tracked, we can just call SaveChanges.
            // If you had a brand-new row scenario, you'd do _context.Congresses.Add(changedRow).
            // But here, we are simply editing an existing item, so we do:
            await _context.SaveChangesAsync();
        }
    }
}
