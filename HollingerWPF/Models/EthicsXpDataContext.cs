using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace HollingerWPF.Models;

public partial class EthicsXpDataContext : DbContext
{
    public EthicsXpDataContext()
    {
    }

    public EthicsXpDataContext(DbContextOptions<EthicsXpDataContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Archive> Archives { get; set; }

    public virtual DbSet<Archivist> Archivists { get; set; }

    public virtual DbSet<Congress> Congresses { get; set; }

    public virtual DbSet<Doc> Docs { get; set; }

    public virtual DbSet<Inquiry> Inquiries { get; set; }

    public virtual DbSet<InquiryCongress> InquiryCongresses { get; set; }

    // protected override void OnConfiguring(...) { ... } // omitted in snapshot

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Archive>(entity =>
        {
            entity.ToTable("Archive");

            entity.Property(e => e.DocFound).HasColumnName("docFound");
            entity.Property(e => e.Hasckey).HasColumnName("HASCKey");
            entity.Property(e => e.Label1).HasColumnName("label1");
            entity.Property(e => e.Label2).HasColumnName("label2");
            entity.Property(e => e.Label3).HasColumnName("label3");
            entity.Property(e => e.Label4).HasColumnName("label4");
            entity.Property(e => e.SubcommitteeOld).HasColumnName("Subcommittee_Old");

            // These columns are stored as 0/1 in DB, so they use .HasConversion<int?>():
            entity.Property(e => e.Printed)
                  .HasConversion<int?>();

            entity.Property(e => e.Classified)
                  .HasConversion<int?>();

            entity.Property(e => e.DocFound)
                  .HasConversion<int?>();

            entity.HasOne(d => d.Congress)
                .WithMany(p => p.Archives)
                .HasForeignKey(d => d.CongressId);

            entity.HasOne(d => d.InquiryCongress)
                .WithMany(p => p.Archives)
                .HasForeignKey(d => d.InquiryCongressId);
        });

        modelBuilder.Entity<Archivist>(entity =>
        {
            entity.ToTable("Archivist");
            entity.Property(e => e.Admin)
                 .HasConversion<int?>();
        });

        modelBuilder.Entity<Congress>(entity =>
        {
            entity.ToTable("Congress");
        });

        modelBuilder.Entity<Doc>(entity =>
        {
            entity.ToTable("Doc");

            entity.Property(e => e.HasckeyOld).HasColumnName("HASCKey_old");
            entity.Property(e => e.UserIdOld).HasColumnName("UserID_old");

            entity.HasOne(d => d.Archive)
                .WithMany(p => p.Docs)
                .HasForeignKey(d => d.ArchiveId);

            entity.HasOne(d => d.Archivist)
                .WithMany(p => p.Docs)
                .HasForeignKey(d => d.ArchivistId);
        });

        modelBuilder.Entity<Inquiry>(entity =>
        {
            entity.ToTable("Inquiry");

            // REMOVED: .HasConversion<int?>() because Archive is now an int in the C# model
            entity.Property(e => e.Archive);
        });

        modelBuilder.Entity<InquiryCongress>(entity =>
        {
            entity.ToTable("InquiryCongress");

            entity.HasOne(d => d.Congress)
                .WithMany(p => p.InquiryCongresses)
                .HasForeignKey(d => d.CongressId);

            entity.HasOne(d => d.Inquiry)
                .WithMany(p => p.InquiryCongresses)
                .HasForeignKey(d => d.InquiryId);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
