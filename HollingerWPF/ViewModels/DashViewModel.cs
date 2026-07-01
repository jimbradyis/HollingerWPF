using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HollingerWPF.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Windows; // for MessageBox
using HollingerWPF.Views;

namespace HollingerWPF.ViewModels
{
    /// <summary>
    /// DashViewModel is the data context for DashWindow.
    /// It manages:
    /// 1) The lists of Congresses, Archivists, Inquiries
    /// 2) The DataGrid of DashRowViewModel (“Total Hollinger Boxes” + each inquiry label row)
    /// 3) The user selection (SelectAll vs. single Congress)
    /// 4) The commands for showing box lists (ShowBoxListCommand)
    ///    and opening the LabelInventoryWindow (ShowLabelInventoryCommand).
    /// 5) Now includes ShowAdminCommand to open the AdminWindow (if user is an admin).
    /// </summary>
    public partial class DashViewModel : ObservableObject
    {
        // ============ Private fields ============

        /// <summary>
        /// The EF DbContext for reading/writing the database.
        /// </summary>
        private readonly EthicsXpDataContext _context;

        /// <summary>
        /// We use IServiceProvider so we can open other windows (HollingerBoxWindow)
        /// and retrieve other ViewModels (HollingerBoxViewModel, LabelInventoryViewModel, etc.).
        /// </summary>
        private readonly IServiceProvider _serviceProvider;

        /// <summary>
        /// The currently logged-in archivist, set by Initialize(...).
        /// </summary>
        private Archivist? _currentArchivist;

        // ============ Constructor ============

        /// <summary>
        /// The constructor is called by DI. We register:
        /// - ShowBoxListCommand (for viewing boxes in HollingerBoxWindow)
        /// - ShowLabelInventoryCommand (for opening LabelInventoryWindow)
        /// </summary>
        public DashViewModel(EthicsXpDataContext context, IServiceProvider serviceProvider)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));

            // (1) Left-click command for DataGrid numeric cells:
            ShowBoxListCommand = new RelayCommand<(DashRowViewModel row, string columnName)>(
                execute: ShowBoxListExecute,
                canExecute: CanShowBoxListExecute
            );

            // (2) Label/Inventory command (used by the “Labels / Box Print” column, for example)
            ShowLabelInventoryCommand = new RelayCommand<DashRowViewModel>(
                OnShowLabelInventoryExecuted
            );
        }

        // ============ Public Properties ============

        /// <summary>
        /// Returns the current Archivist object for reference by child windows.
        /// This is set once the user logs in (DashViewModel.Initialize).
        /// </summary>
        public Archivist? CurrentArchivist => _currentArchivist;

        /// <summary>
        /// We add an IsAdmin property that checks the Admin field (0 or 1).
        /// This is used in the XAML to show/hide the Admin button.
        /// </summary>
        public bool IsAdmin
        {
            get
            {
                // Some DB columns store 'Admin' as int? (0 or 1). Let's treat 1 => true.
                // This returns false if CurrentArchivist is null or Admin != 1.
                return _currentArchivist != null && _currentArchivist.Admin == 1;
            }
        }

        [ObservableProperty]
        private ObservableCollection<Congress> congresses = new();

        [ObservableProperty]
        private ObservableCollection<Archivist> archivists = new();

        [ObservableProperty]
        private ObservableCollection<InquiryCongress> inquiries = new();

        [ObservableProperty]
        private ObservableCollection<DashRowViewModel> dashRows = new();

        [ObservableProperty]
        private string userName = string.Empty;

        /// <summary>
        /// Called from LoginViewModel after the user logs in successfully,
        /// so we know which archivist is current and can display their name.
        /// </summary>
        public void Initialize(Archivist archivistData)
        {
            if (archivistData == null) throw new ArgumentNullException(nameof(archivistData));
            _currentArchivist = archivistData;

            // For display, we combine first + last name
            UserName = ((archivistData.FirstName ?? "") + " " + (archivistData.LastName ?? "")).Trim();
            OnPropertyChanged(nameof(UserName));

            // Also let the UI know if IsAdmin changed
            OnPropertyChanged(nameof(IsAdmin));
        }

        // ============ SelectAll & SelectedCongress ============

        private bool _selectAll;
        /// <summary>
        /// If true, the dash shows “All Congresses” in the label. 
        /// If false, the dash focuses on a single Congress at a time.
        /// This also disables the congress ComboBox if checked.
        /// </summary>
        public bool SelectAll
        {
            get => _selectAll;
            set
            {
                if (SetProperty(ref _selectAll, value))
                {
                    OnPropertyChanged(nameof(CanUseCongressActions));
                    _ = RefreshDataGridRowsAsync();
                    OnPropertyChanged(nameof(CongressLabelText));

                    // Possibly disable ShowBoxListCommand if we only allow single congress for that feature
                    ShowBoxListCommand.NotifyCanExecuteChanged();
                }
            }
        }

        private Congress? _selectedCongress;
        /// <summary>
        /// The single Congress that user picks from the combo box if SelectAll is false.
        /// </summary>
        public Congress? SelectedCongress
        {
            get => _selectedCongress;
            set
            {
                if (SetProperty(ref _selectedCongress, value))
                {
                    OnPropertyChanged(nameof(CanUseCongressActions));

                    // Save the last-chosen congress in app settings
                    if (value != null && !SelectAll)
                    {
                        Properties.Settings.Default.SavedCongressId = value.Id;
                        Properties.Settings.Default.Save();
                    }

                    _ = RefreshDataGridRowsAsync();
                    OnPropertyChanged(nameof(CongressLabelText));

                    // Also notify command can-execute
                    ShowBoxListCommand.NotifyCanExecuteChanged();
                }
            }
        }

        /// <summary>
        /// Returns true if a single congress is selected and user can do certain tasks
        /// like adding new boxes, etc.
        /// </summary>
        public bool CanUseCongressActions => !SelectAll && (SelectedCongress != null);

        /// <summary>
        /// A display label for the chosen congress or “All Congresses” if selectAll is true.
        /// </summary>
        public string CongressLabelText
        {
            get
            {
                if (SelectAll)
                    return "All Congresses";
                return SelectedCongress?.DisplayName ?? string.Empty;
            }
        }

        // ============ Data Loading ============

        /// <summary>
        /// Called once after login (DashWindow_Loaded) to fill Congresses, Archivists, and inquiries.
        /// Then it calls RefreshDataGridRowsAsync() to build the DashRows collection.
        /// </summary>
        public async Task LoadDataAsync()
        {
            // 1) Load all congresses from DB
            var congressList = await _context.Congresses
                .OrderByDescending(c => c.Id)
                .ToListAsync();
            Congresses = new ObservableCollection<Congress>(congressList);

            // 2) Load all archivists
            var archivistList = await _context.Archivists.ToListAsync();
            Archivists = new ObservableCollection<Archivist>(archivistList);

            // 3) Load all inquiry records
            var inquiryList = await _context.InquiryCongresses.ToListAsync();
            Inquiries = new ObservableCollection<InquiryCongress>(inquiryList);

            // 4) Try to restore the last chosen Congress from settings
            int savedId = Properties.Settings.Default.SavedCongressId;
            if (savedId == 0)
            {
                // If no saved id, pick the first congress if it exists
                var firstCongress = congressList.FirstOrDefault();
                if (firstCongress != null)
                {
                    SelectedCongress = firstCongress;
                    Properties.Settings.Default.SavedCongressId = firstCongress.Id;
                    Properties.Settings.Default.Save();
                }
            }
            else
            {
                // Attempt to find the previously saved congress
                var savedCongress = congressList.FirstOrDefault(c => c.Id == savedId);
                if (savedCongress != null)
                {
                    SelectedCongress = savedCongress;
                }
                else
                {
                    // If that congress no longer exists, pick the first
                    var firstCongress = congressList.FirstOrDefault();
                    if (firstCongress != null)
                    {
                        SelectedCongress = firstCongress;
                        Properties.Settings.Default.SavedCongressId = firstCongress.Id;
                        Properties.Settings.Default.Save();
                    }
                }
            }

            // 5) Update label
            OnPropertyChanged(nameof(CongressLabelText));

            // 6) Build out the data grid rows
            await RefreshDataGridRowsAsync();
        }

        /// <summary>
        /// Builds the DashRows collection. 
        /// The first row is “Total Hollinger Boxes,” 
        /// then each distinct InquiryLabel row with counts (Filling, Closed, etc.).
        /// </summary>
        private async Task RefreshDataGridRowsAsync()
        {
            DashRows.Clear();

            // We’ll gather the Archive records depending on SelectAll or single congress
            List<Archive> selectedArchives;
            List<InquiryCongress> relevantInquiries;

            if (SelectAll)
            {
                // 1) All archives from all congresses
                selectedArchives = await _context.Archives.ToListAsync();

                // 2) All InquiryCongresses
                relevantInquiries = await _context.InquiryCongresses
                    .Include(ic => ic.Congress)
                    .ToListAsync();
            }
            else if (SelectedCongress != null)
            {
                int congressId = SelectedCongress.Id;

                selectedArchives = await _context.Archives
                    .Where(a => a.CongressId == congressId)
                    .ToListAsync();

                relevantInquiries = await _context.InquiryCongresses
                    .Include(ic => ic.Congress)
                    .Where(ic => ic.CongressId == congressId)
                    .ToListAsync();
            }
            else
            {
                // If there’s no selection, return nothing
                selectedArchives = new List<Archive>();
                relevantInquiries = new List<InquiryCongress>();
            }

            // The top row = “Total Hollinger Boxes”
            var totalRow = new DashRowViewModel
            {
                HollingerBox = "Total Hollinger Boxes",
                Total = selectedArchives.Count,
                Filling = selectedArchives.Count(a => a.Status == "Filling"),
                Adjust = selectedArchives.Count(a => a.Status == "Adjust"),
                Closed = selectedArchives.Count(a => a.Status == "Closed" && (a.Printed == false || a.Printed == null)),
                PrintLabels = selectedArchives.Count(a => a.Status == "Closed" && a.Printed == true),
                RowType = DashRowType.Total
            };
            DashRows.Add(totalRow);

            // Now handle each inquiry row
            var inquiryData = relevantInquiries
                .Select(ic => (
                    ic,
                    inquiryArchives: selectedArchives
                        .Where(a => a.InquiryCongressId == ic.Id)
                        .ToList()
                ))
                .ToList();

            if (SelectAll)
            {
                // Possibly group them by congress number descending
                var grouped = inquiryData.GroupBy(x => x.ic.Congress?.CongressNo ?? 0);
                var sortedGroups = grouped.OrderByDescending(g => g.Key);

                foreach (var grp in sortedGroups)
                {
                    var withArchives = grp
                        .Where(x => x.inquiryArchives.Count > 0)
                        .OrderBy(x => x.ic.InquiryLabel ?? "")
                        .ToList();
                    var withoutArchives = grp
                        .Where(x => x.inquiryArchives.Count == 0)
                        .OrderBy(x => x.ic.InquiryLabel ?? "")
                        .ToList();

                    var sortedInquiries = withArchives.Concat(withoutArchives);
                    foreach (var (ic, iArchives) in sortedInquiries)
                    {
                        string label = ic.InquiryLabel ?? "Unknown Inquiry";
                        if (ic.Congress != null)
                        {
                            // e.g. “Subcommittee (114th 2015-2016)”
                            label += $" ({ic.Congress.YearLabel} {ic.Congress.Years})";
                        }

                        var inquiryRow = new DashRowViewModel
                        {
                            HollingerBox = label,
                            Total = iArchives.Count,
                            Filling = iArchives.Count(a => a.Status == "Filling"),
                            Adjust = iArchives.Count(a => a.Status == "Adjust"),
                            Closed = iArchives.Count(a => a.Status == "Closed" && (a.Printed == false || a.Printed == null)),
                            PrintLabels = iArchives.Count(a => a.Status == "Closed" && a.Printed == true),
                            RowType = DashRowType.Inquiry
                        };
                        DashRows.Add(inquiryRow);
                    }
                }
            }
            else
            {
                // If single congress, show inquiries in alphabetical order
                var withArchives = inquiryData
                    .Where(x => x.inquiryArchives.Count > 0)
                    .OrderBy(x => x.ic.InquiryLabel ?? "")
                    .ToList();
                var withoutArchives = inquiryData
                    .Where(x => x.inquiryArchives.Count == 0)
                    .OrderBy(x => x.ic.InquiryLabel ?? "")
                    .ToList();

                var sortedInquiries = withArchives.Concat(withoutArchives);
                foreach (var (ic, iArchives) in sortedInquiries)
                {
                    string label = ic.InquiryLabel ?? "Unknown Inquiry";

                    var inquiryRow = new DashRowViewModel
                    {
                        HollingerBox = label,
                        Total = iArchives.Count,
                        Filling = iArchives.Count(a => a.Status == "Filling"),
                        Adjust = iArchives.Count(a => a.Status == "Adjust"),
                        Closed = iArchives.Count(a => a.Status == "Closed" && (a.Printed == false || a.Printed == null)),
                        PrintLabels = iArchives.Count(a => a.Status == "Closed" && a.Printed == true),
                        RowType = DashRowType.Inquiry
                    };
                    DashRows.Add(inquiryRow);
                }
            }
        }

        // ============ ShowBoxListCommand logic ============

        /// <summary>
        /// This command is invoked when the user left-clicks a numeric cell in the DataGrid,
        /// e.g. the “Filling” or “Closed” button. We filter the Archives accordingly
        /// and then open HollingerBoxWindow with that subset, positioned on the LAST box.
        /// </summary>
        public IRelayCommand ShowBoxListCommand { get; }

        /// <summary>
        /// Determines if the command is enabled. It must be a single Congress (SelectAll=false)
        /// and there must be a valid SelectedCongress.
        /// </summary>
        private bool CanShowBoxListExecute((DashRowViewModel row, string columnName) param)
        {
            // If either is missing, disable
            return !SelectAll && SelectedCongress != null;
        }

        /// <summary>
        /// Filters the set of Archives by the row (InquiryLabel or “Total Hollinger Boxes”)
        /// and the columnName (“Filling”, “Closed”, etc.). Then opens HollingerBoxWindow 
        /// showing just that subset, sorted as requested, starting from the last record.
        /// </summary>
        private async void ShowBoxListExecute((DashRowViewModel row, string columnName) param)
        {
            var (rowVm, colName) = param;

            // 1) Must have a valid SelectedCongress (since the command can only run if not null)
            if (SelectedCongress == null)
            {
                return;
            }

            int congressId = SelectedCongress.Id;
            // Start building an EF query for Archives in the chosen congress
            var query = _context.Archives
                         .Include(a => a.InquiryCongress)
                         .Include(a => a.Docs)
                         .Where(a => a.CongressId == congressId);

            // If the row is NOT “Total Hollinger Boxes,” we filter by that label
            if (rowVm.HollingerBox != "Total Hollinger Boxes")
            {
                string label = rowVm.HollingerBox;
                // Because we appended e.g. (114th 2015-2016) in some cases, we need
                // to check if it contains that or not. 
                // But in simplest form, if your row label matches the InquiryLabel exactly,
                // do the direct filter:
                query = query.Where(a => a.InquiryCongress != null
                                         && a.InquiryCongress.InquiryLabel != null
                                         && rowVm.HollingerBox.StartsWith(a.InquiryCongress.InquiryLabel));
            }

            // Filter by the column name
            switch (colName)
            {
                case "Filling":
                    query = query.Where(a => a.Status == "Filling");
                    break;
                case "Adjust":
                    query = query.Where(a => a.Status == "Adjust");
                    break;
                case "Closed":
                    // “Closed” means a.Status == “Closed” && Printed == false/null
                    query = query.Where(a => a.Status == "Closed"
                                        && (a.Printed == false || a.Printed == null));
                    break;
                case "Label Printed":
                    // Means a.Status == “Closed” && a.Printed == true
                    query = query.Where(a => a.Status == "Closed" && a.Printed == true);
                    break;
                case "Total":
                default:
                    // No extra filter
                    break;
            }

            // If the row is “Total Hollinger Boxes,” also sort by InquiryLabel => ArchiveNumber
            if (rowVm.HollingerBox == "Total Hollinger Boxes")
            {
                query = query.OrderBy(a => a.InquiryCongress!.InquiryLabel)
                             .ThenBy(a => a.ArchiveNumber);
            }
            else
            {
                query = query.OrderBy(a => a.ArchiveNumber);
            }

            // Execute the query
            var filteredArchives = await query.ToListAsync();
            if (!filteredArchives.Any())
            {
                MessageBox.Show("No matching boxes found.");
                return;
            }

            // Load these archives into HollingerBoxViewModel, jump to last record
            var boxVm = _serviceProvider.GetRequiredService<HollingerBoxViewModel>();
            boxVm.SetArchivist(_currentArchivist);
            await boxVm.LoadFilteredBoxesAsync(filteredArchives);

            // Show the HollingerBoxWindow
            var boxWindow = _serviceProvider.GetRequiredService<HollingerBoxWindow>();
            boxWindow.DataContext = boxVm;
            boxWindow.Owner = Application.Current.MainWindow;
            boxWindow.ShowDialog();

            // After user closes the box window, refresh the dash if we want updated counts
            await LoadDataAsync();
        }

        // ============ ShowLabelInventoryCommand logic ============

        /// <summary>
        /// This command is invoked (for instance) when the user clicks “Labels / Box Print”
        /// column that displays the same ‘Closed’ number. It opens LabelInventoryWindow
        /// so the user can generate labels or inventory for selected boxes.
        /// </summary>
        public IRelayCommand<DashRowViewModel> ShowLabelInventoryCommand { get; }

        private async void OnShowLabelInventoryExecuted(DashRowViewModel rowVm)
        {
            // Example: filter for “Closed && not Printed” boxes, or whatever logic you want
            var query = _context.Archives
                .Include(a => a.Docs)
                .Include(a => a.InquiryCongress)
                .Where(a => a.Status == "Closed" && (a.Printed == false || a.Printed == null));

            // If single congress
            if (!SelectAll && SelectedCongress != null)
            {
                int cId = SelectedCongress.Id;
                query = query.Where(a => a.CongressId == cId);
            }

            // If the row is not “Total Hollinger Boxes,” filter by InquiryLabel
            if (rowVm.HollingerBox != "Total Hollinger Boxes")
            {
                query = query.Where(a => a.InquiryCongress != null
                                      && a.InquiryCongress.InquiryLabel != null
                                      && rowVm.HollingerBox.StartsWith(a.InquiryCongress.InquiryLabel));
            }

            var closedBoxes = await query.ToListAsync();
            if (!closedBoxes.Any())
            {
                MessageBox.Show("No unprinted Closed boxes found.");
                return;
            }

            // Open LabelInventoryWindow
            var labelVm = _serviceProvider.GetRequiredService<LabelInventoryViewModel>();
            labelVm.LoadClosedBoxes(closedBoxes);

            var labelWindow = _serviceProvider.GetRequiredService<LabelInventoryWindow>();
            labelWindow.DataContext = labelVm;
            labelWindow.Owner = Application.Current.MainWindow;
            labelWindow.ShowDialog();

            // Possibly refresh dash if user marks them as printed
            await LoadDataAsync();
        }

        // ============ Admin Button Command ============

        /// <summary>
        /// A command that opens AdminWindow, but only if user IsAdmin is true.
        /// The button in the DashWindow will be hidden or disabled if !IsAdmin.
        /// </summary>
        [RelayCommand]
        private void ShowAdmin()
        {
            // Launch the AdminWindow
            var adminVM = _serviceProvider.GetRequiredService<AdminViewModel>();
            var adminWindow = _serviceProvider.GetRequiredService<AdminWindow>();

            adminWindow.DataContext = adminVM;
            adminWindow.Owner = Application.Current.MainWindow;
            adminWindow.ShowDialog();
        }
    }
}
