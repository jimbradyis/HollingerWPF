using System;
using System.Collections.Generic;

namespace HollingerWPF.Models;

public partial class Doc
{
    public int Id { get; set; }

    public string DocDescrip { get; set; } = null!;

    public string? Action { get; set; }

    public string? HasckeyOld { get; set; }

    public string? UserIdOld { get; set; }

    public int? ArchivistId { get; set; }

    public int? ArchiveId { get; set; }

    public virtual Archive? Archive { get; set; }

    public virtual Archivist? Archivist { get; set; }
}
