using System;
using System.Collections.Generic;

namespace HollingerWPF.Models;

public partial class InquiryCongress
{
    public int Id { get; set; }

    public int? CongressId { get; set; }

    public int? InquiryId { get; set; }

    public string? InquiryLabel { get; set; }

    public virtual ICollection<Archive> Archives { get; set; } = new List<Archive>();

    public virtual Congress? Congress { get; set; }

    public virtual Inquiry? Inquiry { get; set; }
}
