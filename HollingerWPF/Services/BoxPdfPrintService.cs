using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using iText.Kernel.Events;
using iText.Kernel.Font;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Layout;
using iText.Layout.Borders;
using iText.Layout.Element;
using iText.Layout.Properties;
using iText.Kernel.Pdf.Canvas.Draw;  // for LineSeparator
using iText.IO.Font.Constants;      // for StandardFonts
using iText.Kernel.Utils;           // for PdfMerger

using HollingerWPF.Models;

namespace HollingerWPF.Services
{
    /// <summary>
    /// Generates PDFs in the *old official style* (with the Clerk's name in the header, 
    /// "TITLE OR DESCRIPTION OF CONTENTS" in the body, etc.).
    /// 
    /// - GeneratePdf(...) => Single box official layout.
    /// - GenerateMultiBoxPdf(...) => Merges multiple single-box PDFs into "C:\HollingerReports\Inventory.pdf".
    /// </summary>
    public static class BoxPdfPrintService
    {
        // --------------------------------------------------------------------
        //  1) Single-Box Official PDF
        // --------------------------------------------------------------------
        public static void GeneratePdf(Archive box, string pdfPath)
        {
            // This is the old official style you had before, except that
            // the header will now pull from box.Congress.OfficeOfTheClerk.

            using var writer = new PdfWriter(pdfPath);
            using var pdfDoc = new PdfDocument(writer);
            using var doc = new Document(pdfDoc);

            // Example margins: 1 inch top, half-inch sides/bottom
            doc.SetMargins(72, 36, 36, 36);

            // Attach the NEW header/ footer handlers
            pdfDoc.AddEventHandler(PdfDocumentEvent.START_PAGE, new BoxHeaderEventHandler(box));
            pdfDoc.AddEventHandler(PdfDocumentEvent.END_PAGE, new BoxFooterEventHandler(box));

            PdfFont boldFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
            PdfFont regularFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

            // (1) COMMITTEE line & BOX NO
            string committee = box.Congress?.Committee ?? "";
            string boxKey = box.HollingerBoxKey ?? "";

            Paragraph committeeLine = new Paragraph()
                .Add(new Text("Committee: ").SetFont(boldFont))
                .Add(new Text(committee).SetFont(regularFont))
                .Add(new Text("                   ").SetFont(regularFont))
                .Add(new Text("Box No: ").SetFont(boldFont))
                .Add(new Text(boxKey).SetFont(regularFont))
                .SetMarginBottom(2);
            doc.Add(committeeLine);

            // (2) SUBCOMMITTEE line + "Page 1 of 1"
            // If truly single-page, "Page 1 of 1" is fine
            string subcommittee = box.InquiryCongress?.InquiryLabel ?? "";
            Table subcommitteeTable = new Table(new float[] { 350, 100 })
                .UseAllAvailableWidth()
                .SetBorder(Border.NO_BORDER)
                .SetMarginBottom(5);

            Cell leftCell = new Cell().SetBorder(Border.NO_BORDER);
            leftCell.Add(
                new Paragraph()
                    .Add(new Text("Subcommittee: ").SetFont(boldFont))
                    .Add(new Text(subcommittee).SetFont(regularFont))
            );
            subcommitteeTable.AddCell(leftCell);

            Cell rightCell = new Cell()
                .SetBorder(Border.NO_BORDER)
                .SetTextAlignment(TextAlignment.RIGHT);
            rightCell.Add(new Paragraph("Page 1 of 1").SetFont(regularFont));
            subcommitteeTable.AddCell(rightCell);

            doc.Add(subcommitteeTable);

            // (3) Horizontal line
            doc.Add(new LineSeparator(new SolidLine()).SetMarginTop(5));

            // (4) "TITLE OR DESCRIPTION OF CONTENTS" (centered, bold)
            Paragraph titleLine = new Paragraph("TITLE OR DESCRIPTION OF CONTENTS")
                .SetFont(boldFont)
                .SetFontSize(12)
                .SetTextAlignment(TextAlignment.CENTER)
                .SetMarginBottom(5);
            doc.Add(titleLine);

            // HEADER ROWS for "Key:" and "Description"
            float[] headerCols = { 60, 480 };
            Table headerTable = new Table(headerCols)
                .UseAllAvailableWidth()
                .SetBorder(Border.NO_BORDER);

            // Row 1
            Cell hdrKey = new Cell().SetBorder(Border.NO_BORDER);
            hdrKey.Add(new Paragraph("Key:").SetFont(boldFont));
            headerTable.AddCell(hdrKey);

            Cell hdrDesc = new Cell().SetBorder(Border.NO_BORDER);
            hdrDesc.Add(new Paragraph("Description      (Bill, Jacket, Report or Document Number)")
                        .SetFont(boldFont));
            headerTable.AddCell(hdrDesc);

            doc.Add(headerTable);
            // Horizontal line
            doc.Add(new LineSeparator(new SolidLine()).SetMarginBottom(5));

            // DOC ROWS
            float[] docCols = { 60, 480 };
            Table docsTable = new Table(docCols)
                .UseAllAvailableWidth()
                .SetBorder(Border.NO_BORDER);

            if (box.Docs != null && box.Docs.Count > 0)
            {
                foreach (var d in box.Docs)
                {
                    // Key cell
                    Cell cKey = new Cell().SetBorder(Border.NO_BORDER);
                    cKey.Add(new Paragraph(d.Id.ToString()).SetFont(regularFont));
                    docsTable.AddCell(cKey);

                    // Description cell
                    Cell cDesc = new Cell().SetBorder(Border.NO_BORDER);
                    cDesc.Add(new Paragraph(d.DocDescrip ?? "").SetFont(regularFont));
                    docsTable.AddCell(cDesc);
                }
            }
            else
            {
                // If no Docs, just show a "No Documents" row
                Cell cKey = new Cell(1, 2).SetBorder(Border.NO_BORDER);
                cKey.Add(new Paragraph("No Documents found.").SetFont(regularFont));
                docsTable.AddCell(cKey);
            }
            doc.Add(docsTable);

            doc.Close();
        }


        // --------------------------------------------------------------------
        //  2) Multi-Box PDF, same style, merged into "C:\HollingerReports\Inventory.pdf"
        // --------------------------------------------------------------------
        /// <summary>
        /// Generates a single PDF that has each Archive's official "Box Print"
        /// layout (the exact same as <see cref="GeneratePdf(Archive,string)"/>).
        ///
        /// Then merges them all into one file:  C:\HollingerReports\Inventory.pdf
        /// (You can rename if desired.)
        /// 
        /// If you'd prefer separate PDFs, just remove the merger logic below.
        /// </summary>
        public static string GenerateMultiBoxPdf(List<Archive> boxes)
        {
            if (boxes == null || boxes.Count == 0)
                throw new ArgumentException("No boxes to print.");

            // Ensure the output directory
            string outDir = @"C:\HollingerReports";
            Directory.CreateDirectory(outDir);

            // We'll produce "C:\HollingerReports\Inventory.pdf" as the final
            string finalPdfPath = Path.Combine(outDir, "Inventory.pdf");

            // We generate each box's official PDF into a *temp file*, then merge.
            using (var destStream = new FileStream(finalPdfPath, FileMode.Create, FileAccess.Write))
            using (var finalPdf = new PdfDocument(new PdfWriter(destStream)))
            {
                var merger = new PdfMerger(finalPdf);

                List<string> tempFiles = new List<string>();

                try
                {
                    foreach (var box in boxes)
                    {
                        // Single PDF per box
                        string boxKey = box.HollingerBoxKey ?? ("Box" + box.Id);
                        string tempFile = Path.Combine(outDir, $"TMP_{boxKey}_{Guid.NewGuid()}.pdf");

                        GeneratePdf(box, tempFile);
                        tempFiles.Add(tempFile);

                        // Merge the temp PDF into final
                        using var tempPdf = new PdfDocument(new PdfReader(tempFile));
                        merger.Merge(tempPdf, 1, tempPdf.GetNumberOfPages());
                    }
                }
                finally
                {
                    // Remove temp files
                    foreach (string tf in tempFiles)
                    {
                        try
                        {
                            if (File.Exists(tf))
                                File.Delete(tf);
                        }
                        catch { /* ignore */ }
                    }
                }
            }

            return finalPdfPath;
        }
    }


    // ------------------------------------------------------------------------
    //   UPDATED HEADER EVENT HANDLER
    // ------------------------------------------------------------------------
    /// <summary>
    /// We now receive the <see cref="Archive"/> in the constructor so we can
    /// read <c>_box.Congress.OfficeOfTheClerk</c> instead of the hard-coded
    /// "Lorraine C. Miller, Clerk".
    /// </summary>
    public class BoxHeaderEventHandler : IEventHandler
    {
        private readonly Archive _box;

        public BoxHeaderEventHandler(Archive box)
        {
            _box = box;
        }

        public void HandleEvent(Event @event)
        {
            var docEvent = (PdfDocumentEvent)@event;
            var page = docEvent.GetPage();
            var pageSize = page.GetPageSize();

            var pdfCanvas = new PdfCanvas(page);
            using var canvas = new Canvas(pdfCanvas, pageSize);

            // Example: set font
            canvas.SetFontSize(10);

            PdfFont regularFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);
            PdfFont boldFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);

            // LEFT side: pull from DB (OfficeOfTheClerk) instead of "Lorraine C. Miller, Clerk"
            string clerkFromDb = _box.Congress?.OfficeOfTheClerk ?? "Clerk Name Missing";
            Paragraph clerkLine = new Paragraph(clerkFromDb + ", Clerk")
                .SetFont(boldFont).SetFontSize(10);

            float leftX = pageSize.GetLeft() + 36;
            float topY = pageSize.GetTop() - 20;

            canvas.ShowTextAligned(clerkLine, leftX, topY, TextAlignment.LEFT);

            // RIGHT side: keep "Office of History and Preservation" unchanged
            Paragraph ohpLine = new Paragraph("Office of History and Preservation")
                .SetFont(boldFont).SetFontSize(10);

            float rightX = pageSize.GetRight() - 36;
            canvas.ShowTextAligned(ohpLine, rightX, topY, TextAlignment.RIGHT);

            // Center block: "Office of the Clerk\nU.S. House...\nWashington..."
            Paragraph centerBlock = new Paragraph()
                .Add(new Text("Office of the Clerk\n").SetFont(regularFont))
                .Add(new Text("U.S. House of Representatives\n").SetFont(regularFont))
                .Add(new Text("Washington, DC 20515-6601").SetFont(regularFont));

            float centerX = pageSize.GetWidth() / 2;
            float centerY = topY - 25;
            canvas.ShowTextAligned(centerBlock, centerX, centerY, TextAlignment.CENTER);
        }
    }


    // ------------------------------------------------------------------------
    //   FOOTER EVENT HANDLER (unchanged except reading from _box for year info)
    // ------------------------------------------------------------------------
    public class BoxFooterEventHandler : IEventHandler
    {
        private readonly Archive _box;
        public BoxFooterEventHandler(Archive box)
        {
            _box = box;
        }

        public void HandleEvent(Event @event)
        {
            var docEvent = (PdfDocumentEvent)@event;
            var page = docEvent.GetPage();
            var pageSize = page.GetPageSize();

            float bottomY = pageSize.GetBottom() + 60;
            float tableWidth = pageSize.GetWidth() - 72; // 36pt margins
            float tableX = pageSize.GetLeft() + 36;

            PdfFont boldFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
            PdfFont regularFont = PdfFontFactory.CreateFont(StandardFonts.HELVETICA);

            // We'll use a 3-column table for the footer
            Table footerTable = new Table(new float[] { 200, 200, 200 })
                .SetFixedPosition(tableX, bottomY, tableWidth)
                .SetBorder(Border.NO_BORDER);

            // Row 1: horizontal line spanning 3 columns
            {
                Cell row = new Cell(1, 3).SetBorder(Border.NO_BORDER);
                row.Add(new LineSeparator(new SolidLine()));
                footerTable.AddCell(row);
            }

            // Row 2: yearLabel (left), "CONGRESS" (center), years (right)
            string yearLabel = _box.Congress?.YearLabel ?? "";
            string years = _box.Congress?.Years ?? "";

            {
                Cell c1 = new Cell().SetBorder(Border.NO_BORDER)
                    .SetTextAlignment(TextAlignment.LEFT);
                c1.Add(new Paragraph(yearLabel).SetFont(regularFont));
                footerTable.AddCell(c1);

                Cell c2 = new Cell().SetBorder(Border.NO_BORDER)
                    .SetTextAlignment(TextAlignment.CENTER);
                c2.Add(new Paragraph("CONGRESS").SetFont(regularFont));
                footerTable.AddCell(c2);

                Cell c3 = new Cell().SetBorder(Border.NO_BORDER)
                    .SetTextAlignment(TextAlignment.RIGHT);
                c3.Add(new Paragraph(years).SetFont(regularFont));
                footerTable.AddCell(c3);
            }

            // Row 3: second horizontal line
            {
                Cell row = new Cell(1, 3).SetBorder(Border.NO_BORDER);
                row.Add(new LineSeparator(new SolidLine()));
                footerTable.AddCell(row);
            }

            // Row 4: placeholders
            {
                Cell c1 = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
                footerTable.AddCell(c1);

                Cell c2 = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
                c2.Add(new Paragraph("(for office use only)").SetFont(regularFont).SetFontSize(8));
                footerTable.AddCell(c2);

                Cell c3 = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
                footerTable.AddCell(c3);
            }

            // Row 5: "Transferred to National Archives" + "Office of History..."
            {
                Cell c1 = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
                c1.Add(new Paragraph("Transferred to National Archives").SetFont(regularFont).SetFontSize(8));
                footerTable.AddCell(c1);

                Cell c2 = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
                footerTable.AddCell(c2);

                Cell c3 = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
                c3.Add(new Paragraph("Office of History and Preservation").SetFont(regularFont).SetFontSize(8));
                footerTable.AddCell(c3);
            }

            // Some empty rows for alignment
            for (int i = 0; i < 4; i++)
            {
                Cell c1 = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
                footerTable.AddCell(c1);

                Cell c2 = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
                footerTable.AddCell(c2);

                Cell c3 = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
                footerTable.AddCell(c3);
            }

            // One row with underscores
            {
                string underscores = "_______________________";
                Cell c1 = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
                c1.Add(new Paragraph(underscores));
                footerTable.AddCell(c1);

                Cell c2 = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
                footerTable.AddCell(c2);

                Cell c3 = new Cell().SetBorder(Border.NO_BORDER).SetTextAlignment(TextAlignment.CENTER);
                c3.Add(new Paragraph(underscores));
                footerTable.AddCell(c3);
            }

            // Place the table on the page
            var pdfCanvas = new PdfCanvas(page);
            using var canvas = new Canvas(pdfCanvas, pageSize);
            canvas.Add(footerTable);
        }
    }
}
