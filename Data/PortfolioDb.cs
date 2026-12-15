using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Portofolio.Data;

public class PortfolioDb(DbContextOptions<PortfolioDb> options) : DbContext(options), IDataProtectionKeyContext
{
    /// <summary>Kunci Data Protection (cookie login, token form), agar tetap berlaku setelah restart.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<SiteProfile> Profiles => Set<SiteProfile>();
    public DbSet<SocialLink> SocialLinks => Set<SocialLink>();
    public DbSet<SkillGroup> SkillGroups => Set<SkillGroup>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Experience> Experiences => Set<Experience>();
    public DbSet<StoredFile> Files => Set<StoredFile>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<SiteProfile>(e =>
        {
            e.ToTable("site_profile", t => t.HasCheckConstraint("ck_site_profile_singleton", "\"Id\" = 1"));
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Name).HasMaxLength(100);
            e.Property(x => x.Nickname).HasMaxLength(50);
            e.Property(x => x.Role).HasMaxLength(200);
            e.Property(x => x.Location).HasMaxLength(100);
            e.Property(x => x.RemoteNote).HasMaxLength(200).HasDefaultValue("");
            e.Property(x => x.Tagline).HasMaxLength(300);
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.Theme).HasMaxLength(10).HasDefaultValue(SiteTheme.Dark);
            e.HasOne<StoredFile>().WithMany().HasForeignKey(x => x.CvFileId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<StoredFile>().WithMany().HasForeignKey(x => x.OgImageFileId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<StoredFile>().WithMany().HasForeignKey(x => x.OgImageMasterId).OnDelete(DeleteBehavior.SetNull);
            e.Property(x => x.OgFocusX).HasDefaultValue(0.5f);
            e.Property(x => x.OgFocusY).HasDefaultValue(0.5f);
            e.HasOne<StoredFile>().WithMany().HasForeignKey(x => x.PhotoFileId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<StoredFile>().WithMany().HasForeignKey(x => x.PhotoMasterId).OnDelete(DeleteBehavior.SetNull);
            e.Property(x => x.PhotoFocusX).HasDefaultValue(0.5f);
            e.Property(x => x.PhotoFocusY).HasDefaultValue(0.5f);
        });

        b.Entity<SocialLink>(e =>
        {
            e.ToTable("social_links");
            e.Property(x => x.Label).HasMaxLength(50);
            e.Property(x => x.Href).HasMaxLength(500);
        });

        b.Entity<SkillGroup>(e =>
        {
            e.ToTable("skill_groups");
            e.Property(x => x.Name).HasMaxLength(100);
        });

        b.Entity<Project>(e =>
        {
            e.ToTable("projects");
            e.Property(x => x.Slug).HasMaxLength(100);
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.DemoUrl).HasMaxLength(500);
            e.Property(x => x.RepoUrl).HasMaxLength(500);
            e.HasOne<StoredFile>().WithMany().HasForeignKey(x => x.ImageFileId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<StoredFile>().WithMany().HasForeignKey(x => x.ImageMasterId).OnDelete(DeleteBehavior.SetNull);
            e.Property(x => x.ImageFocusX).HasDefaultValue(0.5f);
            e.Property(x => x.ImageFocusY).HasDefaultValue(0.5f);
        });

        b.Entity<Experience>(e =>
        {
            e.ToTable("experiences");
            e.Property(x => x.Period).HasMaxLength(100);
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Org).HasMaxLength(200);
        });

        b.Entity<DataProtectionKey>().ToTable("data_protection_keys");

        b.Entity<StoredFile>(e =>
        {
            e.ToTable("files");
            e.Property(x => x.FileName).HasMaxLength(255);
            e.Property(x => x.ContentType).HasMaxLength(100);
        });
    }
}
