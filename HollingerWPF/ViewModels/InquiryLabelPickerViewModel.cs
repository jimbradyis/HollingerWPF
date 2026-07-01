using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HollingerWPF.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace HollingerWPF.ViewModels
{
    public class InquiryLabelInfo
    {
        public string InquiryLabel { get; set; } = string.Empty;
        public int BoxCount { get; set; }
        public int InquiryCongressId { get; set; }
    }

    public partial class InquiryLabelPickerViewModel : ObservableObject
    {
        private readonly EthicsXpDataContext _context;

        [ObservableProperty]
        private ObservableCollection<InquiryLabelInfo> labels = new();

        [ObservableProperty]
        private InquiryLabelInfo? selectedItem;

        public InquiryLabelPickerViewModel(EthicsXpDataContext context)
        {
            _context = context;
        }

        public async Task LoadLabelsAsync(int congressId)
        {
            // Only load InquiryCongress entries matching this congress
            var query = await _context.InquiryCongresses
                .Where(ic => ic.CongressId == congressId
                          && ic.InquiryLabel != null)
                .Select(ic => new
                {
                    ic.Id,
                    Label = ic.InquiryLabel,
                    BoxCount = ic.Archives.Count
                })
                .OrderBy(x => x.Label)
                .ToListAsync();

            var items = new ObservableCollection<InquiryLabelInfo>();
            foreach (var row in query)
            {
                items.Add(new InquiryLabelInfo
                {
                    InquiryLabel = row.Label!,
                    BoxCount = row.BoxCount,
                    InquiryCongressId = row.Id
                });
            }

            Labels = items;
        }


    }
}
