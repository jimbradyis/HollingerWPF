using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Linq;
using HollingerWPF.Models;

namespace HollingerWPF.ViewModels
{
    /// <summary>
    /// One line combining year info and inquiry label, displayed in a ListBox inside the DataGrid row.
    /// </summary>
    public partial class InquiryCongressDisplayLine : ObservableObject
    {
        [ObservableProperty]
        private string yearLabelAndYears = "";

        [ObservableProperty]
        private string inquiryLabel = "";
    }

    /// <summary>
    /// Represents one row in the ListInquiries DataGrid.
    /// Each row has:
    ///  - InquiryId (the primary key from DB)
    ///  - ShortName
    ///  - LongName
    ///  - CongressDisplayList (zero or more lines)
    ///  - IsSelected checkbox
    /// </summary>
    public partial class InquiryItem : ObservableObject
    {
        // ***** NEW ***** Store the Inquiry's primary key from the database:
        [ObservableProperty]
        private int inquiryId;

        [ObservableProperty]
        private string shortName = "";

        [ObservableProperty]
        private string longName = "";

        [ObservableProperty]
        private ObservableCollection<InquiryCongressDisplayLine> congressDisplayList
            = new ObservableCollection<InquiryCongressDisplayLine>();

        [ObservableProperty]
        private bool isSelected;
    }

    public partial class ListInquiriesViewModel : ObservableObject
    {
        [ObservableProperty]
        private string windowTitle = "List of Inquiries";

        [ObservableProperty]
        private ObservableCollection<InquiryItem> inquiries
            = new ObservableCollection<InquiryItem>();

        /// <summary>
        /// After the user checks the 'Select' box, we gather them with this method.
        /// </summary>
        public List<InquiryItem> GetSelectedItems()
        {
            return Inquiries.Where(x => x.IsSelected).ToList();
        }

        /// <summary>
        /// Called by the code-behind to populate the Inquiries collection from a sorted
        /// list of Inquiry entities. For each inquiry, we build zero or more lines
        /// in CongressDisplayList (YearLabelAndYears, InquiryLabel), sorted in
        /// descending order by CongressNo for the sub-list.
        /// </summary>
        public void LoadInquiries(List<Inquiry> sortedList)
        {
            Inquiries.Clear();

            foreach (var inq in sortedList)
            {
                var row = new InquiryItem
                {
                    InquiryId = inq.Id, // <--- store the actual DB primary key
                    ShortName = inq.ShortName ?? "",
                    LongName = inq.LongName ?? ""
                };

                // Sort the sub-list in descending order by CongressNo
                var icOrdered = inq.InquiryCongresses
                    .Where(ic => ic.Congress != null)
                    .OrderByDescending(ic => ic.Congress!.CongressNo)
                    .ToList();

                // Build the "CongressDisplayList"
                foreach (var ic in icOrdered)
                {
                    var displayLine = new InquiryCongressDisplayLine
                    {
                        YearLabelAndYears = $"{ic.Congress!.YearLabel} {ic.Congress.Years}",
                        InquiryLabel = ic.InquiryLabel ?? ""
                    };
                    row.CongressDisplayList.Add(displayLine);
                }

                Inquiries.Add(row);
            }
        }
    }
}
