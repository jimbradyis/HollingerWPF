using System;
using System.Collections.Generic;

namespace HollingerWPF.Models
{
    /// <summary>
    /// Represents the Congress record stored in the SQLite database.
    /// </summary>
    public partial class Congress
    {
        /// <summary>
        /// Primary key for the Congress table.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// The numeric identifier for the Congress.
        /// </summary>
        public int CongressNo { get; set; }

        /// <summary>
        /// A string representing the years for this Congress.
        /// </summary>
        public string? Years { get; set; }

        /// <summary>
        /// Used to indicate if this is the default record (e.g., 1 for default, 0 for not).
        /// </summary>
        public int? Default { get; set; }

        /// <summary>
        /// A label for years (e.g., "Session" or "Term").
        /// </summary>
        public string? YearLabel { get; set; }

        /// <summary>
        /// The committee name or identifier related to this Congress.
        /// </summary>
        public string? Committee { get; set; }

        /// <summary>
        /// The Office of the Clerk for this Congress. It is not nullable in the DB, 
        /// so we store it in a non-nullable string in the model. If you want to rely on 
        /// the database’s default, you can initialize this to null! or to the default value.
        /// </summary>
        public string OfficeOfTheClerk { get; set; } = null!;

        /// <summary>
        /// A display-friendly concatenation of YearLabel and Years.
        /// </summary>
        public string DisplayName => $"{YearLabel} {Years}";

        /// <summary>
        /// Relationship: one Congress can have many Archives.
        /// </summary>
        public virtual ICollection<Archive> Archives { get; set; } = new List<Archive>();

        /// <summary>
        /// Relationship: one Congress can have many InquiryCongresses.
        /// </summary>
        public virtual ICollection<InquiryCongress> InquiryCongresses { get; set; } = new List<InquiryCongress>();
    }
}
