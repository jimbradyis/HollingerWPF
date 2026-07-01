using System;
using System.Collections.Generic;

namespace HollingerWPF.Models;

public partial class Archive
{
    public int Id { get; set; }

    public string? Hasckey { get; set; }

    public string? SubcommitteeOld { get; set; }

    public int ArchiveNumber { get; set; }

    public bool? Classified { get; set; }

    public string Status { get; set; } = null!;

    public string? HollingerBoxKey { get; set; }

    public bool? Printed { get; set; }

    public string? Note { get; set; }

    public int? BoxLabelwithoutcongress { get; set; }

    public int? BoxLabelproblem { get; set; }

    public bool? DocFound { get; set; }

    public string? Label1 { get; set; }

    public string? Label2 { get; set; }

    public string? Label3 { get; set; }

    public string? Label4 { get; set; }

    public int? CongressId { get; set; }

    public int? InquiryCongressId { get; set; }

    public virtual Congress? Congress { get; set; }

    public virtual ICollection<Doc> Docs { get; set; } = new List<Doc>();

    public virtual InquiryCongress? InquiryCongress { get; set; }
}
