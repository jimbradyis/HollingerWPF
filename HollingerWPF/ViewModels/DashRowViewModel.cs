namespace HollingerWPF.ViewModels
{
    public enum DashRowType
    {
        Total,
        Inquiry,
        Archivist
    }

    public class DashRowViewModel
    {
        public string HollingerBox { get; set; } = string.Empty;
        public int Total { get; set; }
        public int Filling { get; set; }
        public int Closed { get; set; }
        public int Adjust { get; set; }
        public int PrintLabels { get; set; }

        public DashRowType RowType { get; set; }
    }
}