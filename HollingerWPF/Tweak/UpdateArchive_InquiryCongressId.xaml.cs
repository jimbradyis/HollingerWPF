using HollingerWPF.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace HollingerWPF.Tweak
{
    public partial class UpdateArchive_InquiryCongressId : Window
    {
        public UpdateArchive_InquiryCongressId()
        {
            InitializeComponent();
        }

        private async void btnUpdate_Click(object sender, RoutedEventArgs e)
        {
            //    // Clear status before starting
            //    lblStatus.Content = string.Empty;

            //    try
            //    {
            //        var app = (App)Application.Current;
            //        var context = app.GetServiceProvider().GetRequiredService<EthicsXpDataContext>();

            //        using var transaction = await context.Database.BeginTransactionAsync();

            //        var allArchives = await context.Archives.ToListAsync();

            //        foreach (var archive in allArchives)
            //        {
            //            // Validate CongressId is present
            //            if (!archive.CongressId.HasValue)
            //            {
            //                throw new Exception($"Archive with Id={archive.Id} has no CongressId. Cannot proceed.");
            //            }

            //            // Parse Hasc to get the substring before first '*'
            //            var hascValue = archive.Hasc;
            //            var starIndex = hascValue.IndexOf('*');
            //            if (starIndex < 0)
            //            {
            //                throw new Exception($"Hasc field format error in Archive Id={archive.Id}, Hasc='{hascValue}'. '*' not found.");
            //            }
            //            var parsedHasc = hascValue.Substring(0, starIndex);

            //            // Lookup Inquiry by ShortName == parsedHasc
            //            var matchingInquiries = await context.Inquiries
            //                .Where(i => i.ShortName == parsedHasc)
            //                .ToListAsync();

            //            if (matchingInquiries.Count == 0)
            //            {
            //                throw new Exception($"No Inquiry found for ShortName='{parsedHasc}' (Archive Id={archive.Id}).");
            //            }
            //            if (matchingInquiries.Count > 1)
            //            {
            //                throw new Exception($"Multiple Inquiries found for ShortName='{parsedHasc}' (Archive Id={archive.Id}).");
            //            }

            //            var inquiry = matchingInquiries.First();
            //            var inquiryId = inquiry.Id;

            //            // Now find corresponding InquiryCongress
            //            var matchingInquiryCongress = await context.InquiryCongresses
            //                .Where(ic => ic.CongressId == archive.CongressId && ic.InquiryId == inquiryId)
            //                .ToListAsync();

            //            if (matchingInquiryCongress.Count == 0)
            //            {
            //                throw new Exception($"No InquiryCongress found for CongressId={archive.CongressId} and InquiryId={inquiryId} (Archive Id={archive.Id}).");
            //            }
            //            if (matchingInquiryCongress.Count > 1)
            //            {
            //                throw new Exception($"Multiple InquiryCongress records found for CongressId={archive.CongressId} and InquiryId={inquiryId} (Archive Id={archive.Id}).");
            //            }

            //            var inquiryCongress = matchingInquiryCongress.First();
            //            var inquiryCongressId = inquiryCongress.Id;

            //            // Update the Archive record
            //            archive.InquiryCongressId = inquiryCongressId;
            //        }

            //        // If we get here, no errors have occurred
            //        await context.SaveChangesAsync();
            //        await transaction.CommitAsync();

            //        lblStatus.Content = "Archives updated successfully!";
            //    }
            //    catch (Exception ex)
            //    {
            //        // If error occurs, rollback any pending changes
            //        lblStatus.Content = $"Error updating archives: {ex.Message}";
            //    }
        }
    }
}
