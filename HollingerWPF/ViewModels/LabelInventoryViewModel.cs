using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HollingerWPF.Models;
using HollingerWPF.Services;  // For BoxPdfPrintService if needed
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;

// iText 7
using iText.Kernel.Pdf;
using iText.Kernel.Geom;
using iText.IO.Font.Constants;
using iText.Kernel.Font;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using iText.Layout.Borders;

// Alias iText's VerticalAlignment to avoid confusion with WPF's version
using iTextAlign = iText.Layout.Properties.VerticalAlignment;

namespace HollingerWPF.ViewModels
{
    /// <summary>
    /// A small row model representing each box in the LabelInventoryWindow grid.
    /// </summary>
    public partial class LabelBoxItem : ObservableObject
    {
        [ObservableProperty]
        private int archiveId;

        [ObservableProperty]
        private string hollingerBoxKey = string.Empty;

        [ObservableProperty]
        private string inquiryLabel = string.Empty;

        [ObservableProperty]
        private int docCount;

        [ObservableProperty]
        private bool printed;

        [ObservableProperty]
        private bool isSelected;
    }

    /// <summary>
    /// ViewModel for LabelInventoryWindow.xaml.
    /// Lets the user select closed boxes, generate labels (PDF), or print an inventory PDF.
    /// </summary>
    public partial class LabelInventoryViewModel : ObservableObject
    {
        private readonly EthicsXpDataContext _context;

        public LabelInventoryViewModel(EthicsXpDataContext context)
        {
            _context = context;
            Boxes = new ObservableCollection<LabelBoxItem>();

            // Commands
            SelectAllCommand = new RelayCommand(OnSelectAll);
            UnselectAllCommand = new RelayCommand(OnUnselectAll);
            GenerateLabelsCommand = new RelayCommand(OnGenerateLabels, CanGenerateLabels);
            PrintInventoryCommand = new RelayCommand(OnPrintInventory);
        }

        // ------------------ Data for UI ------------------

        public ObservableCollection<LabelBoxItem> Boxes { get; }

        // E.g. "109th 2005-2006"
        [ObservableProperty]
        private string congressDisplay = string.Empty;

        [ObservableProperty]
        private int totalBoxesCount;

        // *** Make sure to use the generated properties below. ***
        [ObservableProperty]
        private int selectedBoxesCount;      // "Labels Selected"

        [ObservableProperty]
        private int labelSheetCount;         // how many full 8‑label sheets

        [ObservableProperty]
        private int labelSheetRemainder;     // leftover after dividing by 8

        // ------------------ Commands ------------------

        public IRelayCommand SelectAllCommand { get; }
        public IRelayCommand UnselectAllCommand { get; }
        public IRelayCommand GenerateLabelsCommand { get; }
        public IRelayCommand PrintInventoryCommand { get; }

        // ------------------ Load / Recalc Methods ------------------

        /// <summary>
        /// Called when user opens LabelInventoryWindow with a set of "closed boxes."
        /// Fills “Boxes” plus top-level congress info, then calls Recalculate().
        /// </summary>
        public void LoadBoxes(IEnumerable<Archive> archives, Congress congress)
        {
            Boxes.Clear();
            foreach (var a in archives)
            {
                int countDocs = a.Docs?.Count ?? 0;
                var item = new LabelBoxItem
                {
                    ArchiveId = a.Id,
                    HollingerBoxKey = a.HollingerBoxKey ?? "",
                    InquiryLabel = a.InquiryCongress?.InquiryLabel ?? "",
                    DocCount = countDocs,
                    Printed = a.Printed == true
                };

                // Recalc whenever IsSelected or Printed changes
                item.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == nameof(LabelBoxItem.IsSelected)
                     || e.PropertyName == nameof(LabelBoxItem.Printed))
                    {
                        Recalculate();
                    }
                };

                Boxes.Add(item);
            }

            // Fill top display fields
            CongressDisplay = (congress.YearLabel ?? "") + " " + (congress.Years ?? "");
            TotalBoxesCount = Boxes.Count;

            Recalculate();
        }

        /// <summary>
        /// If the parent calls "LoadClosedBoxes" without a single Congress object.
        /// </summary>
        public void LoadClosedBoxes(IEnumerable<Archive> archives)
        {
            Boxes.Clear();
            foreach (var a in archives)
            {
                int countDocs = a.Docs?.Count ?? 0;
                var item = new LabelBoxItem
                {
                    ArchiveId = a.Id,
                    HollingerBoxKey = a.HollingerBoxKey ?? "",
                    InquiryLabel = a.InquiryCongress?.InquiryLabel ?? "",
                    DocCount = countDocs,
                    Printed = a.Printed == true
                };

                item.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == nameof(LabelBoxItem.IsSelected)
                     || e.PropertyName == nameof(LabelBoxItem.Printed))
                    {
                        Recalculate();
                    }
                };

                Boxes.Add(item);
            }

            TotalBoxesCount = Boxes.Count;
            // Not setting "CongressDisplay" if no single Congress.
            Recalculate();
        }

        /// <summary>
        /// Recalculate the selected count, sheet count, and remainder.
        /// IMPORTANT: Use the generated property names so OnPropertyChanged is fired.
        /// </summary>
        private void Recalculate()
        {
            SelectedBoxesCount = Boxes.Count(x => x.IsSelected);

            // Number of full 8‑label sheets
            LabelSheetCount = SelectedBoxesCount / 8;
            LabelSheetRemainder = SelectedBoxesCount % 8;

            // Update the "Generate Labels" button’s CanExecute
            GenerateLabelsCommand.NotifyCanExecuteChanged();
        }

        // ------------------ Command Handlers ------------------

        private void OnSelectAll()
        {
            foreach (var box in Boxes)
            {
                box.IsSelected = true;
            }
            Recalculate();
        }

        private void OnUnselectAll()
        {
            foreach (var box in Boxes)
            {
                box.IsSelected = false;
            }
            Recalculate();
        }

        private bool CanGenerateLabels()
        {
            // only enable if there's at least one box selected
            return SelectedBoxesCount > 0;
        }

        /// <summary>
        /// Main method that generates “Labels.pdf” with 8 labels/page,
        /// each label 3.75" × 2 3/8" with “Box No.” pinned at the bottom,
        /// using a sub‑table approach (2 rows).
        /// 
        /// Then prompts: “Would you like to update the print status to true?”
        /// If user says yes, sets Printed = true in DB for all selected boxes.
        /// </summary>
        private void OnGenerateLabels()
        {
            var selectedItems = Boxes.Where(x => x.IsSelected).ToList();
            if (!selectedItems.Any())
            {
                MessageBox.Show("No boxes selected for label generation.");
                return;
            }

            // Convert them to real Archives from DB
            var ids = selectedItems.Select(i => i.ArchiveId).ToList();
            var archives = _context.Archives
                .Include(a => a.Congress)
                .Include(a => a.InquiryCongress)
                .Where(a => ids.Contains(a.Id))
                .ToList();

            if (!archives.Any())
            {
                MessageBox.Show("No matching Archives found in the database.");
                return;
            }

            // Ensure output folder
            string outDir = @"C:\HollingerReports";
            Directory.CreateDirectory(outDir);

            string pdfPath = System.IO.Path.Combine(outDir, "Labels.pdf");

            // iText creation
            using (var writer = new PdfWriter(pdfPath))
            using (var pdf = new PdfDocument(writer))
            using (var doc = new Document(pdf, PageSize.LETTER))
            {
                doc.SetMargins(36, 36, 36, 36); // half-inch

                const int labelsPerPage = 8;  // 2 columns x 4 rows
                float labelWidthPts = 3.75f * 72f; // 270
                float labelHeightPts = 2.375f * 72f; // ~171

                PdfFont labelFont = PdfFontFactory.CreateFont(StandardFonts.TIMES_ROMAN);

                int index = 0;
                while (index < archives.Count)
                {
                    // Make a 2x4 "pageTable"
                    Table pageTable = new Table(UnitValue.CreatePointArray(new float[] { labelWidthPts, labelWidthPts }))
                        .SetWidth(UnitValue.CreatePointValue(labelWidthPts * 2))
                        .SetFixedLayout();

                    // chunk of up to 8 archives
                    int chunkEnd = System.Math.Min(index + labelsPerPage, archives.Count);
                    var chunk = archives.Skip(index).Take(labelsPerPage).ToList();

                    foreach (var archive in chunk)
                    {
                        // Sub-table for each label (2 rows: top lines + bottom line).
                        Table labelTable = new Table(1)
                            .SetHeight(labelHeightPts)
                            .SetWidth(labelWidthPts)
                            .SetBorder(Border.NO_BORDER)
                            .SetMargin(0)
                            .SetPadding(0);

                        // ========== Top row (flexible) ==========
                        Cell topCell = new Cell()
                            .SetBorder(Border.NO_BORDER)
                            .SetVerticalAlignment(iTextAlign.TOP)
                            .SetPaddingLeft(5)
                            .SetPaddingRight(5)
                            .SetPaddingTop(9);  // Increase top padding if needed

                        // Lines: RG 233, House of Reps, etc.
                        string line1 = "RG 233 Records of the U.S.";
                        string line2 = "House of Representatives";
                        string line3 = (archive.Congress?.YearLabel ?? "") + " Congress";
                        string line4 = archive.Congress?.Committee ?? "";
                        string line5 = archive.InquiryCongress?.InquiryLabel ?? "";

                        string l1 = archive.Label1 ?? "";
                        string l2 = archive.Label2 ?? "";
                        string l3 = archive.Label3 ?? "";
                        string l4 = archive.Label4 ?? "";

                        Paragraph pTop = new Paragraph()
                            .SetFont(labelFont)
                            .SetFontSize(11);

                        pTop.Add(line1 + "\n");
                        pTop.Add(line2 + "\n");
                        pTop.Add(line3 + "\n");
                        pTop.Add(line4 + "\n");
                        pTop.Add(line5 + "\n");

                        // Only add label lines if not empty
                        if (!string.IsNullOrEmpty(l1)) pTop.Add(l1 + "\n");
                        if (!string.IsNullOrEmpty(l2)) pTop.Add(l2 + "\n");
                        if (!string.IsNullOrEmpty(l3)) pTop.Add(l3 + "\n");
                        if (!string.IsNullOrEmpty(l4)) pTop.Add(l4 + "\n");

                        topCell.Add(pTop);
                        labelTable.AddCell(topCell);

                        // ========== Bottom row (pinned) ==========
                        Cell bottomCell = new Cell()
                            .SetBorder(Border.NO_BORDER)
                            .SetVerticalAlignment(iTextAlign.BOTTOM)
                            .SetPaddingLeft(5)
                            .SetPaddingRight(5)
                            .SetPaddingBottom(1); // Possibly adjust if the bottom line is drifting

                        string boxLine = "Box No. " + (archive.HollingerBoxKey ?? "");
                        Paragraph pBottom = new Paragraph(boxLine)
                            .SetFont(labelFont)
                            .SetFontSize(11);

                        bottomCell.Add(pBottom);
                        labelTable.AddCell(bottomCell);

                        // Put labelTable into the parent pageTable
                        Cell pageCell = new Cell().SetBorder(Border.NO_BORDER);
                        pageCell.Add(labelTable);

                        pageTable.AddCell(pageCell);
                    }

                    // If chunk < 8, fill leftover cells
                    int leftover = labelsPerPage - chunk.Count;
                    for (int i = 0; i < leftover; i++)
                    {
                        Cell emptyCell = new Cell().SetBorder(Border.NO_BORDER);
                        pageTable.AddCell(emptyCell);
                    }

                    // Add table
                    doc.Add(pageTable);

                    index += labelsPerPage;
                    if (index < archives.Count)
                    {
                        doc.Add(new AreaBreak(AreaBreakType.NEXT_PAGE));
                    }
                }

                doc.Close();
            }

            // Optionally open the PDF
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = pdfPath,
                    UseShellExecute = true
                });
            }
            catch
            {
                // ignore if no viewer
            }

            // Prompt: "Would you like to update the print status to true?"
            // If user clicks Yes, update them in DB + this viewmodel
            var prompt = MessageBox.Show(
                $"Labels generated at:\n{pdfPath}\n\nWould you like to set the \"Printed\" status to True for these {selectedItems.Count} boxes?",
                "Update Printed?",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question
            );

            if (prompt == MessageBoxResult.Yes)
            {
                // 1) Update the EF Archive records
                foreach (var arc in archives)
                {
                    arc.Printed = true;
                }
                _context.SaveChanges();

                // 2) Update the local UI items so they now show Printed=true
                foreach (var boxItem in selectedItems)
                {
                    boxItem.Printed = true;
                }

                // 3) Recalculate the grid so the user sees the new 'Printed' states
                Recalculate();
            }
        }

        /// <summary>
        /// Called when user clicks "Print Inventory."
        /// Merges selected boxes into "Inventory.pdf" using existing BoxPdfPrintService.
        /// </summary>
        private void OnPrintInventory()
        {
            var selectedItems = Boxes.Where(x => x.IsSelected).ToList();
            if (!selectedItems.Any())
            {
                MessageBox.Show("No boxes selected for printing.");
                return;
            }

            var ids = selectedItems.Select(i => i.ArchiveId).ToList();
            var archives = _context.Archives
                .Include(a => a.Docs)
                .Include(a => a.Congress)
                .Include(a => a.InquiryCongress)
                .Where(a => ids.Contains(a.Id))
                .ToList();

            if (!archives.Any())
            {
                MessageBox.Show("Could not find any matching Archives in DB.");
                return;
            }

            string pdfPath;
            try
            {
                // The existing example method in BoxPdfPrintService
                pdfPath = BoxPdfPrintService.GenerateMultiBoxPdf(archives);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Error generating PDF: " + ex.Message);
                return;
            }

            // open
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = pdfPath,
                    UseShellExecute = true
                });
            }
            catch (System.Exception ex)
            {
                MessageBox.Show("Failed to open PDF: " + ex.Message);
            }
        }
    }
}
