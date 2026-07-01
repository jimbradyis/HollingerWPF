using System.Linq;
using System.Windows;
using HollingerWPF.Models;
using HollingerWPF.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;

namespace HollingerWPF.Views
{
    public partial class EditCongress : Window
    {
        public EditCongress()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // If your VM needs additional post-load initialization, do it here
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }

        // ------------------------------------------------------------------
        //  1) Individuals: load Inquiry.Archive == 3
        // ------------------------------------------------------------------
        private void IndividualsButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not EditCongressViewModel vm)
                return;
            if (vm._originalCongress == null)
                return;

            int currentCongressId = vm._originalCongress.Id;

            // 1) Load from DB
            var all = vm._context.Inquiries
                .Include(i => i.InquiryCongresses)
                .ThenInclude(ic => ic.Congress)
                .Where(i => i.Archive == 3)
                .AsEnumerable()
                .ToList();

            // 2) Exclude inquiries already attached to this congress:
            var filtered = all
                .Where(inq =>
                    !inq.InquiryCongresses.Any(ic => ic.CongressId == currentCongressId)
                )
                .ToList();

            // 3) For each Inquiry, find the highest CongressNo among any of its InquiryCongresses:
            var withHighestNo = filtered
                .Select(i => new
                {
                    Inquiry = i,
                    MaxCongressNo = i.InquiryCongresses
                        .Max(ic => ic.Congress?.CongressNo ?? 0)
                })
                .ToList();

            // 4) Sort descending by MaxCongressNo, then ascending by ShortName
            var sorted = withHighestNo
                .OrderByDescending(x => x.MaxCongressNo)
                .ThenBy(x => x.Inquiry.ShortName ?? string.Empty)
                .Select(x => x.Inquiry)
                .ToList();

            // 5) Now open the ListInquiries window and pass these in
            var sp = ((App)Application.Current).Services;
            var listWindow = sp.GetRequiredService<ListInquiries>();
            var listVm = sp.GetRequiredService<ListInquiriesViewModel>();
            listWindow.DataContext = listVm;

            listVm.WindowTitle = "Individuals Inquiries (Archive=3)";
            listVm.LoadInquiries(sorted);

            bool? result = listWindow.ShowDialog();
            if (result == true)
            {
                var picks = listVm.GetSelectedItems();

                foreach (var pick in picks)
                {
                    var newRow = new EditCongressViewModel.GenericInquiryRow(vm)
                    {
                        InquiryId = pick.InquiryId,  // real ID from DB
                        ShortName = pick.ShortName,
                        LongName = pick.LongName,
                        YearLabelDescription = string.Empty,
                        IsPlaceholderNewRow = false,
                    };

                    vm.MultipleCongressInquiries.Add(newRow);
                }
            }
        }

        // ------------------------------------------------------------------
        //  2) Subcommittees: load Inquiry.Archive == 2
        // ------------------------------------------------------------------
        private void SubcommitteesButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not EditCongressViewModel vm)
                return;
            if (vm._originalCongress == null)
                return;

            int currentCongressId = vm._originalCongress.Id;

            var all = vm._context.Inquiries
                .Include(i => i.InquiryCongresses)
                .ThenInclude(ic => ic.Congress)
                .Where(i => i.Archive == 2)
                .AsEnumerable()
                .ToList();

            var filtered = all
                .Where(inq =>
                    !inq.InquiryCongresses.Any(ic => ic.CongressId == currentCongressId)
                )
                .ToList();

            var withHighestNo = filtered
                .Select(i => new
                {
                    Inquiry = i,
                    MaxCongressNo = i.InquiryCongresses
                        .Max(ic => ic.Congress?.CongressNo ?? 0)
                })
                .ToList();

            var sorted = withHighestNo
                .OrderByDescending(x => x.MaxCongressNo)
                .ThenBy(x => x.Inquiry.ShortName ?? string.Empty)
                .Select(x => x.Inquiry)
                .ToList();

            var sp = ((App)Application.Current).Services;
            var listWindow = sp.GetRequiredService<ListInquiries>();
            var listVm = sp.GetRequiredService<ListInquiriesViewModel>();
            listWindow.DataContext = listVm;

            listVm.WindowTitle = "Subcommittees (Archive=2)";
            listVm.LoadInquiries(sorted);

            bool? result = listWindow.ShowDialog();
            if (result == true)
            {
                var picks = listVm.GetSelectedItems();
                foreach (var pick in picks)
                {
                    var newRow = new EditCongressViewModel.GenericInquiryRow(vm)
                    {
                        InquiryId = pick.InquiryId,
                        ShortName = pick.ShortName,
                        LongName = pick.LongName,
                        YearLabelDescription = string.Empty,
                        IsPlaceholderNewRow = false,
                    };
                    vm.MultipleCongressInquiries.Add(newRow);
                }
            }
        }

        // ------------------------------------------------------------------
        //  3) Other: load Inquiry.Archive == 0
        // ------------------------------------------------------------------
        private void OtherButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is not EditCongressViewModel vm)
                return;
            if (vm._originalCongress == null)
                return;

            int currentCongressId = vm._originalCongress.Id;

            var all = vm._context.Inquiries
                .Include(i => i.InquiryCongresses)
                .ThenInclude(ic => ic.Congress)
                .Where(i => i.Archive == 0)
                .AsEnumerable()
                .ToList();

            var filtered = all
                .Where(inq =>
                    !inq.InquiryCongresses.Any(ic => ic.CongressId == currentCongressId)
                )
                .ToList();

            var withHighestNo = filtered
                .Select(i => new
                {
                    Inquiry = i,
                    MaxCongressNo = i.InquiryCongresses
                        .Max(ic => ic.Congress?.CongressNo ?? 0)
                })
                .ToList();

            var sorted = withHighestNo
                .OrderByDescending(x => x.MaxCongressNo)
                .ThenBy(x => x.Inquiry.ShortName ?? string.Empty)
                .Select(x => x.Inquiry)
                .ToList();

            var sp = ((App)Application.Current).Services;
            var listWindow = sp.GetRequiredService<ListInquiries>();
            var listVm = sp.GetRequiredService<ListInquiriesViewModel>();
            listWindow.DataContext = listVm;

            listVm.WindowTitle = "Other (Archive=0)";
            listVm.LoadInquiries(sorted);

            bool? result = listWindow.ShowDialog();
            if (result == true)
            {
                var picks = listVm.GetSelectedItems();
                foreach (var pick in picks)
                {
                    var newRow = new EditCongressViewModel.GenericInquiryRow(vm)
                    {
                        InquiryId = pick.InquiryId,
                        ShortName = pick.ShortName,
                        LongName = pick.LongName,
                        YearLabelDescription = string.Empty,
                        IsPlaceholderNewRow = false,
                    };
                    vm.MultipleCongressInquiries.Add(newRow);
                }
            }
        }
    }
}
