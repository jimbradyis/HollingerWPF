using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using HollingerWPF.Models;

namespace HollingerWPF.Services
{
    /// <summary>
    /// Generates a .docx file for a given Hollinger Box, using only Open XML (no Word Interop).
    /// </summary>
    public static class OpenXmlBoxPrintService
    {
        /// <summary>
        /// Creates a .docx with repeated table headers, page numbering, 
        /// and the Documents listing, storing it at <paramref name="filePath"/>.
        /// </summary>
        public static void GenerateDocx(Archive boxData, string filePath)
        {
            // Safety checks
            if (boxData == null) throw new ArgumentNullException(nameof(boxData));
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentNullException(nameof(filePath));

            // 1) Create or overwrite the .docx file
            using (WordprocessingDocument doc =
                WordprocessingDocument.Create(filePath, WordprocessingDocumentType.Document))
            {
                // Add main doc part
                MainDocumentPart mainPart = doc.AddMainDocumentPart();
                mainPart.Document = new Document(new Body());

                // 2) Add a header with "Page X of Y" in the top-right
                AddHeaderWithPageNumbers(doc);

                // 3) Add our content to the document Body
                Body body = mainPart.Document.Body ?? new Body();

                // a) The 2-row table with repeated heading rows
                body.Append(CreateBoxInfoTable(boxData));

                // b) The multiline "Note:"
                var notePara = new Paragraph(new Run(new Text("Note: " + (boxData.Note ?? ""))));
                body.Append(notePara);

                // c) The "Documents" label, underlined
                // One way to do underline: set run property
                var docLabelPara = new Paragraph();
                var runProps = new RunProperties(new Underline() { Val = UnderlineValues.Single });
                var run = new Run(new Text("Documents")) { RunProperties = runProps };
                docLabelPara.Append(run);
                body.Append(docLabelPara);

                // d) The Docs table
                body.Append(CreateDocsTable(boxData));

                mainPart.Document.Save();
            }
        }

        /// <summary>
        /// Inserts a header with "Page X of Y" right-aligned in the primary header.
        /// </summary>
        private static void AddHeaderWithPageNumbers(WordprocessingDocument doc)
        {
            // 1) Add a new HeaderPart
            var mainPart = doc.MainDocumentPart;
            var headerPart = mainPart.AddNewPart<HeaderPart>();
            string rId = mainPart.GetIdOfPart(headerPart);

            // 2) Build the header's contents
            var header = new Header();

            // Right-aligned paragraph with "Page " field, " of " field
            var paragraphProps = new ParagraphProperties(
                new Justification() { Val = JustificationValues.Right }
            );
            var paragraph = new Paragraph(paragraphProps);

            // "Page "
            paragraph.Append(
                new Run(new Text("Page "))
            );

            // Insert {PAGE} field
            paragraph.Append(
                new SimpleField() { Instruction = "PAGE" }
            );

            // " of "
            paragraph.Append(
                new Run(new Text(" of "))
            );

            // Insert {NUMPAGES} field
            paragraph.Append(
                new SimpleField() { Instruction = "NUMPAGES" }
            );

            header.Append(paragraph);

            // 3) Save to the HeaderPart
            headerPart.Header = header;
            headerPart.Header.Save();

            // 4) Link this header to the doc's SectionProperties
            var sectionProps = new SectionProperties(
                new HeaderReference()
                {
                    Type = HeaderFooterValues.Default,
                    Id = rId
                }
                // If you want a separate FirstPage header, you'd add 
                // new HeaderReference { Type = HeaderFooterValues.First, Id = rId } 
                // plus a TitlePage element, etc.
            );

            // Append the section properties to the end of the body
            doc.MainDocumentPart.Document.Body.Append(sectionProps);
        }

        /// <summary>
        /// Creates a 2-row table with repeated heading rows for the box fields:
        ///   Row1: Congress - Year, HollingerBoxKey, Status
        ///   Row2: InquiryLabel, HASCKey, BoxLabelWithoutCongress
        /// </summary>
        private static Table CreateBoxInfoTable(Archive box)
        {
            var table = new Table();

            // Table properties
            var tblProps = new TableProperties(
                new TableWidth { Width = "0", Type = TableWidthUnitValues.Auto }
            );
            table.Append(tblProps);

            // FIRST ROW (marked as repeated heading)
            var tr1 = new TableRow(
                new TableRowProperties(new TableHeader())
            );
            tr1.Append(
                MakeCell("Congress:"),
                MakeCell($"{box.Congress?.YearLabel} {box.Congress?.Years}"),
                MakeCell("Hollinger Box Key:"),
                MakeCell(box.HollingerBoxKey ?? ""),
                MakeCell("Status:"),
                MakeCell(box.Status ?? "")
            );
            table.Append(tr1);

            // SECOND ROW (also heading)
            var tr2 = new TableRow(
                new TableRowProperties(new TableHeader())
            );
            tr2.Append(
                MakeCell("Inquiry:"),
                MakeCell(box.InquiryCongress?.InquiryLabel ?? ""),
                MakeCell("HASC Key:"),
                MakeCell(box.Hasckey ?? ""),
                MakeCell("Box Label without Congress:"),
                MakeCell(box.BoxLabelwithoutcongress?.ToString() ?? "")
            );
            table.Append(tr2);

            return table;
        }

        /// <summary>
        /// Creates a 2-column table listing the docs. 
        /// First row is a repeated heading row: "Archivist" | "Docs"
        /// Then each doc is row: 
        ///   left => "FirstName LastName" + newline + "ID: ??"
        ///   right => doc description
        /// </summary>
        private static Table CreateDocsTable(Archive box)
        {
            var table = new Table();
            table.AppendChild(new TableProperties(
                new TableWidth { Width = "0", Type = TableWidthUnitValues.Auto }
            ));

            var docs = box.Docs?.ToList() ?? new List<Doc>();
            if (docs.Count == 0)
            {
                // Single row: "No Documents found."
                var row = new TableRow(
                    new TableRowProperties(new TableHeader()), // mark as heading if you want
                    MakeCell("No Documents found.", 2)
                );
                table.Append(row);
                return table;
            }

            // Header row
            var headerRow = new TableRow(
                new TableRowProperties(new TableHeader())
            );
            headerRow.Append(
                MakeCell("Archivist"),
                MakeCell("Docs")
            );
            table.Append(headerRow);

            // Fill doc rows
            foreach (var doc in docs)
            {
                var archivistFull =
                    (doc.Archivist?.FirstName ?? "") + " " + (doc.Archivist?.LastName ?? "");
                var row = new TableRow();

                // Left cell: "FirstName LastName\nID: ???"
                row.Append(MakeCell(archivistFull + "\nID: " + doc.Id));

                // Right cell: doc description
                row.Append(MakeCell(doc.DocDescrip));

                table.Append(row);
            }

            return table;
        }

        /// <summary>
        /// Helper to quickly make a TableCell with text. Optionally span multiple columns.
        /// </summary>
        private static TableCell MakeCell(string text, int colspan = 1)
        {
            var cellProps = new TableCellProperties();
            if (colspan > 1)
            {
                cellProps.Append(new GridSpan() { Val = colspan });
            }

            var cell = new TableCell(cellProps);
            // Insert the text inside a Paragraph -> Run -> Text
            var p = new Paragraph(new Run(new Text(text ?? "")));
            cell.Append(p);
            return cell;
        }
    }
}
