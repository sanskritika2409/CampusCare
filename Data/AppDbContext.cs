using CampusCare.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CampusCare.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<StatusHistory> StatusHistories => Set<StatusHistory>();
    public DbSet<Feedback> Feedback => Set<Feedback>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<Feedback>(e =>
        {
            e.HasIndex(f => f.ComplaintId).IsUnique();
            e.HasOne(f => f.Complaint).WithOne().HasForeignKey<Feedback>(f => f.ComplaintId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(f => f.SubmittedBy).WithMany().HasForeignKey(f => f.SubmittedById).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Category>(e =>
        {
            e.HasIndex(c => c.Name).IsUnique();
        });

        b.Entity<Complaint>(e =>
        {
            e.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(c => c.Priority).HasConversion<string>().HasMaxLength(20);

            // Restrict everywhere: deleting a user/category should never wipe complaints
            e.HasOne(c => c.Category).WithMany(cat => cat.Complaints)
                .HasForeignKey(c => c.CategoryId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(c => c.CreatedBy).WithMany()
                .HasForeignKey(c => c.CreatedById).OnDelete(DeleteBehavior.Restrict);

            e.HasOne(c => c.AssignedTo).WithMany(u => u.AssignedComplaints)
                .HasForeignKey(c => c.AssignedToId).OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(c => c.Status);
            e.HasIndex(c => c.CreatedAt);
        });

        b.Entity<StatusHistory>(e =>
        {
            e.Property(h => h.FromStatus).HasConversion<string>().HasMaxLength(20);
            e.Property(h => h.ToStatus).HasConversion<string>().HasMaxLength(20);

            e.HasOne(h => h.Complaint).WithMany(c => c.History)
                .HasForeignKey(h => h.ComplaintId).OnDelete(DeleteBehavior.Cascade);

            e.HasOne(h => h.ChangedBy).WithMany()
                .HasForeignKey(h => h.ChangedById).OnDelete(DeleteBehavior.Restrict);
        });
    }

    // SQLite hands dates back with Kind=Unspecified, which makes the browser
    // treat them as local time. This makes every DateTime come back as UTC.
    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<DateTime>().HaveConversion<UtcDateConverter>();
        builder.Properties<DateTime?>().HaveConversion<NullableUtcDateConverter>();
    }
}

public class UtcDateConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateConverter()
        : base(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
    {
    }
}

public class NullableUtcDateConverter : ValueConverter<DateTime?, DateTime?>
{
    public NullableUtcDateConverter()
        : base(v => v, v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v)
    {
    }
}
