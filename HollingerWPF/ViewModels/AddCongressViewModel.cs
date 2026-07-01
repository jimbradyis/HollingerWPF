using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HollingerWPF.Models;
using System.Linq;
using System.Threading.Tasks;
using System.Windows; // For MessageBox if you want to display errors or info

namespace HollingerWPF.ViewModels
{
    /// <summary>
    /// ViewModel for the AddCongress window. 
    /// Allows the user to add a new Congress record, 
    /// or "fill in" textboxes automatically based on the previous (largest Id) record.
    /// </summary>
    public partial class AddCongressViewModel : ObservableObject
    {
        private readonly EthicsXpDataContext _context;

        // --- Backing fields for your Congress properties (these back the TextBoxes). ---
        // Each is decorated with [ObservableProperty], which auto-generates the property 
        // and raises OnPropertyChanged for UI updates.

        [ObservableProperty]
        private int congressNo;                  // e.g. 118, 119, etc.

        [ObservableProperty]
        private string? years;                   // e.g. "2023-2024"

        [ObservableProperty]
        private string? yearLabel;               // e.g. "118th"

        [ObservableProperty]
        private string? committee;               // from the old record, e.g. "Committee on Ethics"

        [ObservableProperty]
        private string? officeOfTheClerk;        // e.g. "Cheryl L. Johnson, Clerk"

        [ObservableProperty]
        private int? defaultValue;
        // Note: The entity class calls it "Default". In C#, "default" is a keyword, 
        // so we name it "defaultValue" in the ViewModel.

        // We keep a reference to the Window, in case we want to set DialogResult or close it.
        private Window? _window;

        /// <summary>
        /// Constructor: we receive the DbContext via dependency injection.
        /// We can then call the database to read or write rows.
        /// </summary>
        public AddCongressViewModel(EthicsXpDataContext context)
        {
            _context = context;
            // Provide any default placeholders if you wish:
            OfficeOfTheClerk = "Office of the Clerk";
        }

        /// <summary>
        /// This is called from the Window's code-behind once the DataContext is set, 
        /// so the VM can close the Window with DialogResult, etc.
        /// </summary>
        public void SetWindow(Window wnd)
        {
            _window = wnd;
        }

        // -----------------------------------------------------------------
        //  COMMANDS
        // -----------------------------------------------------------------

        /// <summary>
        /// The user clicked "Save" to create a brand new Congress record in the DB.
        /// Then we set DialogResult = true to close the window. 
        /// </summary>
        [RelayCommand]
        private void Save()
        {
            // Basic validation:
            if (CongressNo <= 0)
            {
                MessageBox.Show("Please enter a valid (non-zero) CongressNo.");
                return;
            }

            // Create a new Congress entity and populate it:
            var newCongress = new Congress
            {
                CongressNo = this.CongressNo,
                Years = this.Years,
                YearLabel = this.YearLabel,
                Committee = this.Committee,
                OfficeOfTheClerk = string.IsNullOrWhiteSpace(this.OfficeOfTheClerk)
                                   ? "Unknown Clerk"
                                   : this.OfficeOfTheClerk!,
                Default = this.DefaultValue
            };

            _context.Congresses.Add(newCongress);
            _context.SaveChanges();

            // After saving successfully, close the AddCongress window:
            if (_window != null)
            {
                _window.DialogResult = true;
            }
        }

        /// <summary>
        /// The command that fires when the "Fill-in" radio button is checked.
        /// This queries the DB for the Congress with the largest Id, 
        /// increments its CongressNo by 1, and fills in the textboxes accordingly.
        /// </summary>
        [RelayCommand]
        private async Task FillinAsync()
        {
            // 1) Pull the record with the highest ID:
            var lastRecord = _context.Congresses
                                     .OrderByDescending(c => c.Id)
                                     .FirstOrDefault();

            if (lastRecord == null)
            {
                // If there's no prior record in the table, handle gracefully:
                MessageBox.Show("No existing Congress record was found in the database.");
                return;
            }

            // 2) Copy the "old" fields from the last record:
            //    We'll increment CongressNo by 1, but keep Committee and OfficeOfTheClerk the same.
            int nextCongressNo = lastRecord.CongressNo + 1;
            string lastCommittee = lastRecord.Committee ?? "";
            string lastOfficeOfTheClerk = lastRecord.OfficeOfTheClerk ?? "";

            // 3) Decide how to fill out Years/YearLabel based on that nextCongressNo:
            string nextYears = "";
            string nextYearLabel = "";

            // Below is a simple chain of if statements that match your 
            // "if CongressNo_New == 118 then Years='2023-2024' YearLabel='118th'" etc.
            // For a large set, you might prefer a switch or dictionary approach. 
            // We'll do a standard if/else if chain for clarity.

            if (nextCongressNo == 118) { nextYears = "2023-2024"; nextYearLabel = "118th"; }
            else if (nextCongressNo == 119) { nextYears = "2025-2026"; nextYearLabel = "119th"; }
            else if (nextCongressNo == 120) { nextYears = "2027-2028"; nextYearLabel = "120th"; }
            else if (nextCongressNo == 121) { nextYears = "2029-2030"; nextYearLabel = "121st"; }
            else if (nextCongressNo == 122) { nextYears = "2031-2032"; nextYearLabel = "122nd"; }
            else if (nextCongressNo == 123) { nextYears = "2033-2034"; nextYearLabel = "123rd"; }
            else if (nextCongressNo == 124) { nextYears = "2035-2036"; nextYearLabel = "124th"; }
            else if (nextCongressNo == 125) { nextYears = "2037-2038"; nextYearLabel = "125th"; }
            else if (nextCongressNo == 126) { nextYears = "2039-2040"; nextYearLabel = "126th"; }
            else if (nextCongressNo == 127) { nextYears = "2041-2042"; nextYearLabel = "127th"; }
            else if (nextCongressNo == 128) { nextYears = "2043-2044"; nextYearLabel = "128th"; }
            else if (nextCongressNo == 129) { nextYears = "2045-2046"; nextYearLabel = "129th"; }
            else if (nextCongressNo == 130) { nextYears = "2047-2048"; nextYearLabel = "130th"; }
            else
            {

                // If none of the above matched, you might choose either to:
                // (1) leave them blank, 
                // (2) or set a default value. 
                // We'll just do nothing here for now.
            }

            // 4) Assign them to the VM properties, so our textboxes will show them:
            CongressNo = nextCongressNo;
            Committee = lastCommittee;
            OfficeOfTheClerk = lastOfficeOfTheClerk;
            Years = nextYears;
            YearLabel = nextYearLabel;

            // Not required to do anything else. 
            // The UI (TextBoxes) will update automatically via data binding.
        }

        /// <summary>
        /// The command that fires when the "Clear" radio button is checked.
        /// This simply sets the textboxes to empty or zero.
        /// </summary>
        [RelayCommand]
        private void Clear()
        {
            // For "Clear," we want to blank out everything.
            CongressNo = 0;
            Years = "";
            YearLabel = "";
            Committee = "";
            OfficeOfTheClerk = "";
            defaultValue = null;  // or 0, if you prefer
        }
    }
}
