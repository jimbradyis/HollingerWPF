using System;
using System.Collections.Generic;

namespace HollingerWPF.Models;

public partial class Inquiry
{
    public int Id { get; set; }

    public string? ShortName { get; set; }

    public string? LongName { get; set; }

    public string? Password { get; set; }

    public string? Note { get; set; }

    // CHANGED: was bool, now int
    public int Archive { get; set; }

    public virtual ICollection<InquiryCongress> InquiryCongresses { get; set; } = new List<InquiryCongress>();
}
