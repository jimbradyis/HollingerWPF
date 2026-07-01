using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HollingerWPF.Models;
using HollingerWPF.Services;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO; // <--- needed to Directory.CreateDirectory, File.ReadAllBytes
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace HollingerWPF.ViewModels
{
    /// <summary>
    /// The HollingerBoxViewModel controls the HollingerBoxWindow.
    /// It displays one "Archive" record at a time, with possible navigation
    /// among multiple Archives. The user can add docs, delete docs,
    /// set status to 'Closed', etc.
    ///
    /// *** This version has the updated BoxPrintAsync that first saves
    ///     to disk at C:\HollingerReports\<HollingerBoxKey>.pdf, then
    ///     optionally reads it into memory, and finally opens it. ***
    /// </summary>
    public partial class HollingerBoxViewModel : ObservableObject
    {
        // ============ Private Fields ============

        /// <summary>
        /// EF DbContext for reading/writing Archives and Docs.
        /// </summary>
        private readonly EthicsXpDataContext _context;

        /// <summary>
        /// In-memory list of all Archive records being displayed in this window.
        /// For example, all boxes for a given Inquiry, or a filtered subset from the dash.
        /// </summary>
        private List<Archive> _allBoxes = new();

        /// <summary>
        /// The zero-based index into _allBoxes for the currently displayed Archive.
        /// </summary>
        private int _currentIndex = -1;

        /// <summary>
        /// Track if there are local unsaved changes in the CurrentBox (like notes or labels).
        /// We may prompt the user to save or discard before navigating away.
        /// </summary>
        private bool _hasPendingChanges;

        /// <summary>
        /// The currently logged-in archivist, used for AddDoc, etc.
        /// </summary>
        private Archivist? _currentArchivist;

        // ============ Constructor ============

        public HollingerBoxViewModel(EthicsXpDataContext context)
        {
            _context = context ?? throw new System.ArgumentNullException(nameof(context));
        }

        // ============ Public Properties ============

        /// <summary>
        /// The currently displayed Archive. This can change when we navigate 
        /// among _allBoxes (First, Prev, Next, Last).
        /// </summary>
        [ObservableProperty]
        private Archive? currentBox;

        /// <summary>
        /// The docs associated with CurrentBox. This is shown in a DataGrid in the UI.
        /// We refresh it whenever CurrentBox changes.
        /// </summary>
        public ObservableCollection<Doc> Docs { get; private set; } = new();

        /// <summary>
        /// The doc that the user selected in the DataGrid (for deletion, etc.).
        /// </summary>
        [ObservableProperty]
        private Doc? selectedDoc;

        /// <summary>
        /// Return the 1-based position of the current item in _allBoxes. 
        /// If _currentIndex is 0, position is 1, etc.
        /// </summary>
        public int CurrentPosition => _currentIndex + 1;

        /// <summary>
        /// A small string "X of Y" to show e.g. "3 of 7" in the UI.
        /// </summary>
        public string PositionDisplay => $"{CurrentPosition} of {_allBoxes.Count}";

        /// <summary>
        /// A convenience for reading the ArchiveNumber from the CurrentBox.
        /// You used to show "Current: 123" with it.
        /// </summary>
        public int BoxNumber => CurrentBox?.ArchiveNumber ?? 0;

        /// <summary>
        /// A small label "Boxes: N" to display how many total boxes are associated 
        /// with this same Inquiry (not always used).
        /// </summary>
        public string BoxesDisplay => $"Boxes: {GetTotalBoxesForThisInquiry()}";

        /// <summary>
        /// A debugging or reference label like "Current: 123" for the box.
        /// </summary>
        public string CurrentDisplay => $"Current: {BoxNumber}";

        // ============ Archivist ============

        /// <summary>
        /// Allows the dash or login logic to set the current user,
        /// so we know which ArchivistId to use when adding docs.
        /// </summary>
        public void SetArchivist(Archivist? archivist) => _currentArchivist = archivist;

        // ============ LOAD Boxes (Two Approaches) ============

        /// <summary>
        /// Approach A: Typically used when the user picks an InquiryCongress and clicks "New," 
        /// so we might create a brand-new Archive or simply load them. 
        /// This was in your original code.
        /// </summary>
        public async Task LoadBoxesForInquiryCongressAsync(int inquiryCongressId, bool createNew)
        {
            // 1) Load existing boxes for that inquiry
            _allBoxes = await _context.Archives
                .Include(a => a.Docs)
                .Where(a => a.InquiryCongressId == inquiryCongressId)
                .OrderBy(a => a.ArchiveNumber)
                .ToListAsync();

            if (createNew)
            {
                // 2) Possibly create a new Archive for that inquiry
                var icRecord = await _context.InquiryCongresses
                    .Include(ic => ic.Inquiry)
                    .Include(ic => ic.Congress)
                    .FirstOrDefaultAsync(ic => ic.Id == inquiryCongressId);

                if (icRecord == null)
                {
                    MessageBox.Show($"No InquiryCongress found for ID = {inquiryCongressId}.");
                    return;
                }

                // pick an ArchiveNumber that is 1 higher than the highest existing
                int highestArchiveNumber = _allBoxes.Any()
                    ? _allBoxes.Max(a => a.ArchiveNumber)
                    : 0;

                var newBox = new Archive
                {
                    InquiryCongressId = inquiryCongressId,
                    CongressId = icRecord.CongressId,
                    Status = "Filling",
                    ArchiveNumber = highestArchiveNumber + 1,
                    Printed = false,
                    Classified = false,
                    BoxLabelwithoutcongress = 0,
                };

                // Build a Hasckey example: "ShortName * 12 * 117"
                string shortName = icRecord.Inquiry?.ShortName ?? "";
                int congressNo = icRecord.Congress?.CongressNo ?? 0;
                newBox.Hasckey = $"{shortName} * {newBox.ArchiveNumber} * {congressNo}";

                // Insert new box
                _context.Archives.Add(newBox);
                await _context.SaveChangesAsync();
                _hasPendingChanges = false;

                // Reload all boxes so new one is included
                _allBoxes = await _context.Archives
                    .Include(a => a.Docs)
                    .Where(a => a.InquiryCongressId == inquiryCongressId)
                    .OrderBy(a => a.ArchiveNumber)
                    .ToListAsync();

                // Move to the brand-new box
                _currentIndex = _allBoxes.Count - 1;
            }
            else
            {
                // If not creating new, start at the first
                _currentIndex = 0;
            }

            await SetCurrentBoxByIndexAsync();

            // Also refresh Docs in UI
            if (CurrentBox != null)
            {
                Docs = new ObservableCollection<Doc>(CurrentBox.Docs);
                OnPropertyChanged(nameof(Docs));
            }
        }

        /// <summary>
        /// Approach B: Load a *filtered* list of Archives (passed in by the dash),
        /// then just open at the LAST record. This is used by the new numeric-cell logic.
        /// </summary>
        public async Task LoadFilteredBoxesAsync(List<Archive> archives)
        {
            // If there were unsaved changes from a prior set, we could handle them.
            // For simplicity, let’s assume we discard or ignore them.
            _hasPendingChanges = false;

            // Replace _allBoxes with the new subset
            _allBoxes = archives;

            // Position on the last record
            _currentIndex = _allBoxes.Count - 1;

            await SetCurrentBoxByIndexAsync();
        }

        // ============ Navigation ============

        /// <summary>
        /// Updates CurrentBox and Docs based on _currentIndex,
        /// and resets _hasPendingChanges to false, because we just loaded from DB.
        /// </summary>
        private async Task SetCurrentBoxByIndexAsync()
        {
            if (_allBoxes.Count == 0 || _currentIndex < 0 || _currentIndex >= _allBoxes.Count)
            {
                CurrentBox = null;
                Docs = new ObservableCollection<Doc>();
                OnPropertyChanged(nameof(Docs));
            }
            else
            {
                CurrentBox = _allBoxes[_currentIndex];
                Docs = new ObservableCollection<Doc>(CurrentBox.Docs);
                OnPropertyChanged(nameof(Docs));
            }

            RefreshNavigationCommands();
            RefreshAllProperties();

            _hasPendingChanges = false;

            // Just a placeholder if we needed async operations
            await Task.CompletedTask;
        }

        /// <summary>
        /// Called in multiple places to ensure the First/Prev/Next/Last button states
        /// are correct, e.g. disabled if at first record, etc.
        /// </summary>
        private void RefreshNavigationCommands()
        {
            FirstCommand.NotifyCanExecuteChanged();
            PreviousCommand.NotifyCanExecuteChanged();
            NextCommand.NotifyCanExecuteChanged();
            LastCommand.NotifyCanExecuteChanged();
        }

        // ============ Navigation RelayCommands ============

        [RelayCommand(CanExecute = nameof(CanGoFirst))]
        public async Task FirstAsync()
        {
            if (!await CheckPendingChangesAsync()) return;
            if (_allBoxes.Count == 0) return;

            _currentIndex = 0;
            await SetCurrentBoxByIndexAsync();
        }
        private bool CanGoFirst => _currentIndex > 0;

        [RelayCommand(CanExecute = nameof(CanGoPrevious))]
        public async Task PreviousAsync()
        {
            if (!await CheckPendingChangesAsync()) return;
            if (_allBoxes.Count == 0) return;

            if (_currentIndex > 0)
            {
                _currentIndex--;
                await SetCurrentBoxByIndexAsync();
            }
        }
        private bool CanGoPrevious => _currentIndex > 0;

        [RelayCommand(CanExecute = nameof(CanGoNext))]
        public async Task NextAsync()
        {
            if (!await CheckPendingChangesAsync()) return;
            if (_allBoxes.Count == 0) return;

            if (_currentIndex < _allBoxes.Count - 1)
            {
                _currentIndex++;
                await SetCurrentBoxByIndexAsync();
            }
        }
        private bool CanGoNext => (_allBoxes.Count > 0) && (_currentIndex < _allBoxes.Count - 1);

        [RelayCommand(CanExecute = nameof(CanGoLast))]
        public async Task LastAsync()
        {
            if (!await CheckPendingChangesAsync()) return;
            if (_allBoxes.Count == 0) return;

            _currentIndex = _allBoxes.Count - 1;
            await SetCurrentBoxByIndexAsync();
        }
        private bool CanGoLast => (_allBoxes.Count > 0) && (_currentIndex < _allBoxes.Count - 1);

        /// <summary>
        /// Checks if _hasPendingChanges is true. If so, we optionally ask the user 
        /// whether to save or discard. Return true if navigation can proceed, 
        /// or false if the user canceled. 
        /// Right now, we do not offer "Cancel," only "Yes" or "No."
        /// </summary>
        private async Task<bool> CheckPendingChangesAsync()
        {
            if (_hasPendingChanges && CurrentBox != null)
            {
                var result = MessageBox.Show(
                    "You have unsaved changes. Save before navigating?",
                    "Unsaved Changes",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning
                );
                if (result == MessageBoxResult.Yes)
                {
                    // Attempt to save
                    await SaveAsync();
                }
                else
                {
                    // Discard changes by reloading from DB
                    _context.Entry(CurrentBox).Reload();
                    _hasPendingChanges = false;
                    RefreshAllProperties();
                }
            }
            // Return true => proceed
            return true;
        }

        // ============ Saving and Deleting Boxes ============

        [RelayCommand]
        public async Task SaveAsync()
        {
            if (CurrentBox == null) return;

            // If user sets Status = "Closed" but there’s no HollingerBoxKey, automatically assign one
            if (CurrentBox.Status == "Closed"
                && string.IsNullOrWhiteSpace(CurrentBox.HollingerBoxKey)
                && CurrentBox.CongressId != null)
            {
                int cId = CurrentBox.CongressId.Value;
                int maxLabel = await _context.Archives
                    .Where(a => a.CongressId == cId && a.BoxLabelwithoutcongress.HasValue)
                    .MaxAsync(a => (int?)a.BoxLabelwithoutcongress) ?? 0;

                int nextLabel = maxLabel + 1;
                CurrentBox.BoxLabelwithoutcongress = nextLabel;

                int cNo = CurrentBox.Congress?.CongressNo ?? 0;
                CurrentBox.HollingerBoxKey = $"{cNo}-{nextLabel}";
            }

            await _context.SaveChangesAsync();
            _hasPendingChanges = false;

            // Refresh some UI properties
            OnPropertyChanged(nameof(BoxesDisplay));
            OnPropertyChanged(nameof(CurrentDisplay));
            OnPropertyChanged(nameof(CurrentBox));
        }

        [RelayCommand]
        public async Task DeleteAsync()
        {
            // If unsaved changes, prompt
            if (!await CheckPendingChangesAsync()) return;
            if (CurrentBox == null) return;

            string hascKey = CurrentBox.Hasckey ?? "(no HASCKey)";
            var confirmResult = MessageBox.Show(
                $"You are about to delete the current Hollinger box {hascKey}.\nThis action is irreversible. Continue!!?",
                "Delete Confirmation",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning
            );
            if (confirmResult != MessageBoxResult.Yes)
            {
                return;
            }

            // Proceed with delete
            _context.Archives.Remove(CurrentBox);
            await _context.SaveChangesAsync();

            // Remove from local list
            var removedIndex = _allBoxes.FindIndex(a => a.Id == CurrentBox.Id);
            if (removedIndex >= 0)
                _allBoxes.RemoveAt(removedIndex);

            // Shift index
            if (removedIndex >= _allBoxes.Count)
                removedIndex = _allBoxes.Count - 1;
            _currentIndex = removedIndex;

            await SetCurrentBoxByIndexAsync();
        }

        [RelayCommand]
        public async Task NewAsync()
        {
            // If unsaved changes, prompt
            if (!await CheckPendingChangesAsync()) return;
            if (CurrentBox?.InquiryCongressId == null) return;

            await LoadBoxesForInquiryCongressAsync(CurrentBox.InquiryCongressId.Value, createNew: true);
        }

        // ============ Printing ============
        [RelayCommand]
        public async Task BoxPrintAsync()
        {
            /*
             * Updated so that:
             *   1) We first create the directory C:\HollingerReports if it doesn't exist.
             *   2) We generate the single-box PDF into a file named:
             *         C:\HollingerReports\<HollingerBoxKey>.pdf
             *   3) We optionally read that file into memory (pdfBytes) if needed.
             *   4) We open the PDF from disk using the default OS PDF viewer (Process.Start).
             */
            if (!await CheckPendingChangesAsync()) return;
            if (CurrentBox == null)
            {
                MessageBox.Show("No current box to print.");
                return;
            }

            // If there's no HollingerBoxKey, you may want to enforce that the box must be 'Closed'.
            if (string.IsNullOrWhiteSpace(CurrentBox.HollingerBoxKey))
            {
                MessageBox.Show("Cannot generate PDF; HollingerBoxKey is missing.");
                return;
            }

            try
            {
                // 1) Ensure the C:\HollingerReports folder
                string outDir = @"C:\HollingerReports";
                Directory.CreateDirectory(outDir);

                // 2) Build a PDF filename based on HollingerBoxKey
                //    e.g.  C:\HollingerReports\109-54.pdf
                string pdfPath = Path.Combine(
                    outDir,
                    CurrentBox.HollingerBoxKey + ".pdf"
                );

                // 3) Generate PDF
                BoxPdfPrintService.GeneratePdf(CurrentBox, pdfPath);

                // 4) (Optional) read into memory if you need the raw bytes for something:
                //    e.g. uploading to the web, or something else.
                //    This is similar to how "Print Inventory" merges them into memory, etc.
                byte[] pdfBytes = File.ReadAllBytes(pdfPath);
                // pdfBytes now contains the entire PDF data. You can do something with it if needed.

                // 5) Launch the PDF with default viewer
                Process.Start(new ProcessStartInfo
                {
                    FileName = pdfPath,
                    UseShellExecute = true
                });
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"Failed to create PDF: {ex.Message}",
                                "PDF Error",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
            }
        }

        // ============ Documents ============

        [RelayCommand]
        public async Task AddDocAsync()
        {
            if (!await CheckPendingChangesAsync()) return;
            if (!CanEditDocs)
            {
                MessageBox.Show("Cannot add documents in Closed status.");
                return;
            }
            if (CurrentBox?.Id == null)
            {
                MessageBox.Show("No current box to attach the document to.");
                return;
            }
            if (_currentArchivist == null)
            {
                MessageBox.Show("Archivist info missing. Please ensure you’re logged in.");
                return;
            }

            var newDoc = new Doc
            {
                ArchiveId = CurrentBox.Id,
                DocDescrip = "New Document",
                ArchivistId = _currentArchivist.Id
            };
            _context.Docs.Add(newDoc);
            await _context.SaveChangesAsync();

            Docs.Add(newDoc);
            _hasPendingChanges = false;
        }

        [RelayCommand]
        public async Task DeleteDocAsync()
        {
            if (SelectedDoc == null) return;
            if (!CanEditDocs)
            {
                MessageBox.Show("Cannot delete documents in Closed status.");
                return;
            }

            var result = MessageBox.Show(
                $"Are you sure you want to delete Doc #{SelectedDoc.Id}?",
                "Confirm",
                MessageBoxButton.YesNo
            );

            if (result == MessageBoxResult.Yes)
            {
                _context.Docs.Remove(SelectedDoc);
                await _context.SaveChangesAsync();
                Docs.Remove(SelectedDoc);
                SelectedDoc = null;
            }
        }

        // ============ Properties (Note, Labels, Status, etc.) ============

        public string? Note
        {
            get => CurrentBox?.Note;
            set
            {
                if (CurrentBox != null && CurrentBox.Note != value)
                {
                    CurrentBox.Note = value;
                    _hasPendingChanges = true;
                    OnPropertyChanged();
                }
            }
        }

        public string? Label1
        {
            get => CurrentBox?.Label1;
            set
            {
                if (SetLabelProperty(value, nameof(Label1)))
                {
                    _hasPendingChanges = true;
                    OnPropertyChanged();
                }
            }
        }

        public string? Label2
        {
            get => CurrentBox?.Label2;
            set
            {
                if (SetLabelProperty(value, nameof(Label2)))
                {
                    _hasPendingChanges = true;
                    OnPropertyChanged();
                }
            }
        }

        public string? Label3
        {
            get => CurrentBox?.Label3;
            set
            {
                if (SetLabelProperty(value, nameof(Label3)))
                {
                    _hasPendingChanges = true;
                    OnPropertyChanged();
                }
            }
        }

        public string? Label4
        {
            get => CurrentBox?.Label4;
            set
            {
                if (SetLabelProperty(value, nameof(Label4)))
                {
                    _hasPendingChanges = true;
                    OnPropertyChanged();
                }
            }
        }

        public string CurrentStatus
        {
            get => CurrentBox?.Status ?? "Filling";
            set
            {
                if (CurrentBox != null && CurrentBox.Status != value)
                {
                    CurrentBox.Status = value;
                    _hasPendingChanges = true;
                    OnPropertyChanged();

                    // Refresh related properties
                    OnPropertyChanged(nameof(IsReadOnly));
                    OnPropertyChanged(nameof(CanEditDocs));
                    OnPropertyChanged(nameof(IsDocsReadOnly));
                    OnPropertyChanged(nameof(CanChangePrinted));
                    OnPropertyChanged(nameof(AvailableStatusOptions));
                }
            }
        }

        public IEnumerable<string> AvailableStatusOptions
        {
            get
            {
                if (CurrentStatus == "Filling")
                    return new[] { "Filling", "Closed" };
                else
                    return new[] { "Closed", "Adjust" };
            }
        }

        public bool? Classified
        {
            get => CurrentBox?.Classified;
            set
            {
                if (CurrentBox != null && CurrentBox.Classified != value)
                {
                    CurrentBox.Classified = value;
                    _hasPendingChanges = true;
                    OnPropertyChanged();
                }
            }
        }

        public bool? Printed
        {
            get => CurrentBox?.Printed;
            set
            {
                if (CurrentBox != null && CurrentBox.Printed != value)
                {
                    CurrentBox.Printed = value;
                    _hasPendingChanges = true;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsReadOnly => CurrentStatus == "Closed";

        public bool CanEditDocs => CurrentStatus == "Filling" || CurrentStatus == "Adjust";

        public bool IsDocsReadOnly => !CanEditDocs;

        public bool CanChangePrinted => Printed == true;

        // ============ Helper Methods ============

        /// <summary>
        /// Count how many boxes exist in the DB for the same InquiryCongressId as the CurrentBox.
        /// We show "Boxes: N" in the UI as a reference.
        /// </summary>
        private int GetTotalBoxesForThisInquiry()
        {
            if (CurrentBox?.InquiryCongressId == null) return 0;
            return _context.Archives.Count(a => a.InquiryCongressId == CurrentBox.InquiryCongressId);
        }

        /// <summary>
        /// Refresh all property bindings if we do a big update to CurrentBox or reloading from DB.
        /// This ensures the UI sees the new values in the text fields, combos, etc.
        /// </summary>
        private void RefreshAllProperties()
        {
            OnPropertyChanged(nameof(CurrentBox));
            OnPropertyChanged(nameof(Classified));
            OnPropertyChanged(nameof(Printed));
            OnPropertyChanged(nameof(Note));
            OnPropertyChanged(nameof(Label1));
            OnPropertyChanged(nameof(Label2));
            OnPropertyChanged(nameof(Label3));
            OnPropertyChanged(nameof(Label4));
            OnPropertyChanged(nameof(CurrentStatus));
            OnPropertyChanged(nameof(IsReadOnly));
            OnPropertyChanged(nameof(CanEditDocs));
            OnPropertyChanged(nameof(IsDocsReadOnly));
            OnPropertyChanged(nameof(CanChangePrinted));
            OnPropertyChanged(nameof(AvailableStatusOptions));
            OnPropertyChanged(nameof(BoxesDisplay));
            OnPropertyChanged(nameof(CurrentDisplay));
            OnPropertyChanged(nameof(CurrentPosition));
            OnPropertyChanged(nameof(PositionDisplay));
        }

        /// <summary>
        /// A helper to set string properties (Label1..Label4). 
        /// Returns true if changed, or false if the value was already identical.
        /// </summary>
        private bool SetLabelProperty(string? value, string propName)
        {
            if (CurrentBox == null) return false;

            var prop = typeof(Archive).GetProperty(propName);
            if (prop != null)
            {
                var currentVal = prop.GetValue(CurrentBox) as string;
                if (currentVal != value)
                {
                    prop.SetValue(CurrentBox, value);
                    return true;
                }
            }
            return false;
        }
    }
}
