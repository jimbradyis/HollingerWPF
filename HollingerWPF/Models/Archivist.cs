using System;
using System.Collections.Generic;

namespace HollingerWPF.Models;

public partial class Archivist
{
    public int Id { get; set; }

    public string ArchivistLogin { get; set; } = null!;

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public int? LoggedIn { get; set; }
    public int? Admin { get; set; }

    public string? Password { get; set; }

    public string? Note { get; set; }

    public virtual ICollection<Doc> Docs { get; set; } = new List<Doc>();
}
