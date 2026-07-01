using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HollingerWPF.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace HollingerWPF.ViewModels
{
    public partial class EditCongressViewModel : ObservableObject
    {
        private Window? _window;
        internal readonly EthicsXpDataContext _context;
        internal Congress? _originalCongress;

        // ------------------------------
        //  Basic Congress Fields
        // ------------------------------
        [ObservableProperty]
        private int congressNo;

        [ObservableProperty]
        private string? years;

        [ObservableProperty]
        private string? yearLabel;

        [ObservableProperty]
        private string? committee;

        [ObservableProperty]
        private string? officeOfTheClerk;


        // ------------------------------
        //  Four Expanders
        // ------------------------------

        /// <summary>
        /// Expander #1: ALL archived inquiries (Inquiry.Archive == 1).
        /// We want attached ones first, then unattached, each group sorted by ShortName.
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<GenericInquiryRow> archivedInquiries = new();

        /// <summary>
        /// Expander #2: Attached inquiries that are NOT archived
        /// AND belong to multiple distinct congresses.
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<GenericInquiryRow> multipleCongressInquiries = new();

        /// <summary>
        /// Expander #3: Attached inquiries that are NOT archived
        /// AND belong to exactly one congress (this one).
        /// (We will also support adding new rows here.)
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<GenericInquiryRow> singleCongressInquiries = new();

        /// <summary>
        /// Expander #4: Read-only union of everything attached to this Congress.
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<InquiryForCongressRow> selectedInquiries = new();


        // For Expander #4's header, e.g. "Inquiries for '118th Congress From 2023-2024'"
        public string InquiriesForTitle => $"All Inquiries for {YearLabel} Congress From {Years}";


        public EditCongressViewModel(EthicsXpDataContext context)
        {
            _context = context;
        }

        public void SetWindow(Window wnd)
        {
            _window = wnd;
        }

        // --------------------------------------------------------------------
        //  LoadCongress(...) - Called by AdminWindow
        // --------------------------------------------------------------------
        public void LoadCongress(Congress existing)
        {
            _originalCongress = existing;

            // Fill in left-side fields
            CongressNo = existing.CongressNo;
            Years = existing.Years;
            YearLabel = existing.YearLabel;
            Committee = existing.Committee;
            OfficeOfTheClerk = existing.OfficeOfTheClerk;

            // Load the data for all four expanders
            LoadExpanderData();
        }

        /// <summary>
        /// This is the main routine that populates the four expanders
        /// after we set or update the _originalCongress.
        /// We'll also insert a “placeholder row” in Expander #3 for adding a new Inquiry.
        /// </summary>
        private void LoadExpanderData()
        {
            if (_originalCongress == null) return;

            // Clear existing collections
            archivedInquiries.Clear();
            multipleCongressInquiries.Clear();
            singleCongressInquiries.Clear();
            selectedInquiries.Clear();

            int currentCongressId = _originalCongress.Id;

            // ----------------------------------------------------------------
            //  Expander #4: All attached inquiries (read-only)
            // ----------------------------------------------------------------
            var attachedIcs = _context.InquiryCongresses
                .Include(ic => ic.Inquiry)
                .Where(ic => ic.CongressId == currentCongressId)
                .ToList();

            foreach (var icRow in attachedIcs)
            {
                var inq = icRow.Inquiry;
                if (inq == null) continue;

                selectedInquiries.Add(new InquiryForCongressRow
                {
                    ShortName = inq.ShortName ?? "",
                    LongName = inq.LongName ?? "",
                    InquiryLabel = icRow.InquiryLabel ?? ""
                });
            }

            // ----------------------------------------------------------------
            //  Expander #1: ALL archived inquiries
            //               (attached ones first, then unattached)
            // ----------------------------------------------------------------
            var allArchived = _context.Inquiries
                .Include(i => i.InquiryCongresses)
                .Where(i => i.Archive == 1)
                .AsEnumerable()
                .OrderByDescending(i => i.InquiryCongresses.Any(ic => ic.CongressId == currentCongressId))
                .ThenBy(i => i.ShortName)
                .ToList();

            foreach (var inq in allArchived)
            {
                var existingIC = inq.InquiryCongresses
                    .FirstOrDefault(x => x.CongressId == currentCongressId);

                var row = new GenericInquiryRow(this)
                {
                    InquiryId = inq.Id,
                    ShortName = inq.ShortName ?? "",
                    LongName = inq.LongName ?? "",
                    _existingIC = existingIC,
                    YearLabelDescription = existingIC?.InquiryLabel ?? ""
                };
                archivedInquiries.Add(row);
            }

            // ----------------------------------------------------------------
            //  The attached non-archived inquiries: separate them into #2 or #3
            // ----------------------------------------------------------------
            var attachedNonArchived = attachedIcs
                .Where(ic => ic.Inquiry != null && ic.Inquiry.Archive != 1)
                .ToList();

            foreach (var icRow in attachedNonArchived)
            {
                var inq = icRow.Inquiry!;
                int inquiryId = inq.Id;

                // how many distinct congresses does it belong to?
                var allCongIds = _context.InquiryCongresses
                    .Where(xx => xx.InquiryId == inquiryId)
                    .Select(xx => xx.CongressId)
                    .Distinct()
                    .ToList();
                int countCong = allCongIds.Count;

                var rowVm = new GenericInquiryRow(this)
                {
                    InquiryId = inq.Id,
                    ShortName = inq.ShortName ?? "",
                    LongName = inq.LongName ?? "",
                    _existingIC = icRow,
                    YearLabelDescription = icRow.InquiryLabel ?? ""
                };

                if (countCong > 1)
                {
                    multipleCongressInquiries.Add(rowVm);
                }
                else
                {
                    singleCongressInquiries.Add(rowVm);
                }
            }

            // ----------------------------------------------------------------
            //  Finally, add the “placeholder row” to Expander #3 to allow new Inquiries
            // ----------------------------------------------------------------
            var addRow = new GenericInquiryRow(this)
            {
                InquiryId = 0,
                ShortName = string.Empty,
                LongName = string.Empty,
                _existingIC = null,
                YearLabelDescription = string.Empty,
                IsPlaceholderNewRow = true
            };
            singleCongressInquiries.Add(addRow);
        }

        /// <summary>
        /// A helper that refreshes ONLY Expander #4’s "selectedInquiries"
        /// from the database, leaving the other expanders (#1, #2, #3)
        /// untouched. This prevents newly added rows in #2 from disappearing.
        /// </summary>
        internal void ReloadExpander4()
        {
            if (_originalCongress == null) return;
            selectedInquiries.Clear();

            int currentCongressId = _originalCongress.Id;
            var attachedIcs = _context.InquiryCongresses
                .Include(ic => ic.Inquiry)
                .Where(ic => ic.CongressId == currentCongressId)
                .ToList();

            foreach (var icRow in attachedIcs)
            {
                var inq = icRow.Inquiry;
                if (inq == null) continue;

                selectedInquiries.Add(new InquiryForCongressRow
                {
                    ShortName = inq.ShortName ?? "",
                    LongName = inq.LongName ?? "",
                    InquiryLabel = icRow.InquiryLabel ?? ""
                });
            }
        }

        // --------------------------------------------------------------------
        //  Save()
        // --------------------------------------------------------------------
        [RelayCommand]
        private void Save()
        {
            if (_originalCongress == null) return;

            _originalCongress.CongressNo = this.CongressNo;
            _originalCongress.Years = this.Years;
            _originalCongress.YearLabel = this.YearLabel;
            _originalCongress.Committee = this.Committee;
            _originalCongress.OfficeOfTheClerk =
                string.IsNullOrWhiteSpace(this.OfficeOfTheClerk)
                ? "Unknown Clerk"
                : this.OfficeOfTheClerk!;

            _context.SaveChanges();

            if (_window != null)
            {
                _window.DialogResult = true;
            }
        }


        // --------------------------------------------------------------------
        //  Row Classes
        // --------------------------------------------------------------------
        public partial class GenericInquiryRow : ObservableObject
        {
            private readonly EditCongressViewModel _parentVM;
            internal InquiryCongress? _existingIC;

            public int InquiryId { get; set; }
            public string ShortName { get; set; } = "";
            public string LongName { get; set; } = "";

            // This is the “DisplayName” that we store in InquiryCongress.InquiryLabel.
            [ObservableProperty]
            private string yearLabelDescription = "";

            // Distinguish real row from the special “Add new inquiry” placeholder.
            public bool IsPlaceholderNewRow { get; set; } = false;

            // If we have a real InquiryCongress row => “Del”; else => “Add”
            public bool HasInquiryCongress => (_existingIC != null);
            public string ActionLabel => HasInquiryCongress ? "Del" : "Add";

            public GenericInquiryRow(EditCongressViewModel parent)
            {
                _parentVM = parent;
            }

            private RelayCommand? _toggleCommand;
            public RelayCommand ToggleCommand
            {
                get
                {
                    return _toggleCommand ??= new RelayCommand(() =>
                    {
                        if (HasInquiryCongress)
                            AttemptDeleteInquiryCongress();
                        else
                            EnsureInquiryCongress(); // “Add”
                    });
                }
            }

            /// <summary>
            /// Called if user clicks “Add” on a row with no existing InquiryCongress
            /// or the special placeholder row. We do two main scenarios:
            ///   (1) brand-new Inquiry (if InquiryId == 0),
            ///   (2) attach an existing Inquiry to this Congress (if InquiryId != 0).
            /// </summary>
            private void EnsureInquiryCongress()
            {
                if (_parentVM._originalCongress == null) return;
                var db = _parentVM._context;
                int currentCongressId = _parentVM._originalCongress.Id;

                // Validate that YearLabelDescription is not blank.
                if (string.IsNullOrWhiteSpace(YearLabelDescription))
                {
                    MessageBox.Show(
                        "DisplayName is required. Please fill out the 'DisplayName' field before clicking 'Add'.",
                        "Missing DisplayName",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                    return;
                }

                // =============== (1) BRAND NEW INQUIRY? ===============
                if (InquiryId == 0 && IsPlaceholderNewRow)
                {
                    // Check required fields
                    if (string.IsNullOrWhiteSpace(ShortName)
                     || string.IsNullOrWhiteSpace(LongName))
                    {
                        MessageBox.Show(
                            "All fields are required. Please fill in ShortName, LongName, and DisplayName."
                        );
                        return;
                    }

                    var newInq = new Inquiry
                    {
                        ShortName = this.ShortName,
                        LongName = this.LongName,
                        Archive = 0
                    };
                    db.Inquiries.Add(newInq);
                    db.SaveChanges();

                    var newIC = new InquiryCongress
                    {
                        InquiryId = newInq.Id,
                        CongressId = currentCongressId,
                        InquiryLabel = this.YearLabelDescription
                    };
                    db.InquiryCongresses.Add(newIC);
                    db.SaveChanges();

                    // This newly created row is no longer “placeholder.”
                    _existingIC = newIC;
                    OnPropertyChanged(nameof(HasInquiryCongress));
                    OnPropertyChanged(nameof(ActionLabel));

                    // Refresh only Expander #4 so user sees the new item in the read‐only list
                    _parentVM.ReloadExpander4();
                    return;
                }

                // =============== (2) ATTACH EXISTING INQUIRY? ===============
                if (InquiryId != 0 && _existingIC == null)
                {
                    var existingInquiry = db.Inquiries
                        .FirstOrDefault(i => i.Id == InquiryId);
                    if (existingInquiry == null)
                    {
                        MessageBox.Show("This Inquiry does not exist in the database anymore.");
                        return;
                    }

                    bool alreadyAttached = db.InquiryCongresses.Any(ic =>
                        ic.InquiryId == existingInquiry.Id
                        && ic.CongressId == currentCongressId
                    );
                    if (alreadyAttached)
                    {
                        MessageBox.Show("This Inquiry is already attached to the congress.");
                        return;
                    }

                    var attachIC = new InquiryCongress
                    {
                        InquiryId = existingInquiry.Id,
                        CongressId = currentCongressId,
                        InquiryLabel = this.YearLabelDescription
                    };
                    db.InquiryCongresses.Add(attachIC);
                    db.SaveChanges();

                    _existingIC = attachIC;
                    OnPropertyChanged(nameof(HasInquiryCongress));
                    OnPropertyChanged(nameof(ActionLabel));

                    // Refresh only Expander #4
                    _parentVM.ReloadExpander4();
                }
            }

            private void AttemptDeleteInquiryCongress()
            {
                if (_parentVM._originalCongress == null) return;
                if (_existingIC == null) return;

                var result = MessageBox.Show(
                    "Remove this Inquiry from the Congress?\n(This deletes the row in InquiryCongress.)",
                    "Confirm",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question
                );
                if (result != MessageBoxResult.Yes) return;

                bool hasBoxes = _parentVM._context.Archives
                    .Any(a => a.InquiryCongressId == _existingIC.Id);

                if (hasBoxes)
                {
                    MessageBox.Show(
                        "Cannot delete because there are Hollinger boxes referencing this Inquiry.",
                        "Delete Denied",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                    return;
                }

                _parentVM._context.InquiryCongresses.Remove(_existingIC);
                _parentVM._context.SaveChanges();

                _existingIC = null;
                YearLabelDescription = "";

                OnPropertyChanged(nameof(HasInquiryCongress));
                OnPropertyChanged(nameof(ActionLabel));

                // Refresh only Expander #4 so it disappears from the read‐only list
                _parentVM.ReloadExpander4();
            }
        }

        /// <summary>
        /// Read-only row for Expander #4.
        /// Shows ShortName, LongName, InquiryLabel
        /// </summary>
        public partial class InquiryForCongressRow : ObservableObject
        {
            [ObservableProperty]
            private string shortName = "";

            [ObservableProperty]
            private string longName = "";

            [ObservableProperty]
            private string inquiryLabel = "";
        }
    }
}
