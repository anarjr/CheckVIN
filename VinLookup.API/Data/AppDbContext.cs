using Microsoft.EntityFrameworkCore;
using VinLookup.API.Entities;

namespace VinLookup.API.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<VinSearch> VinSearches => Set<VinSearch>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<VinSearch>(entity =>
        {
            entity.Property(x => x.Vin).HasMaxLength(17).IsRequired();
            entity.Property(x => x.Make).HasMaxLength(200);
            entity.Property(x => x.Model).HasMaxLength(200);

            // SQL Server drops DateTime.Kind; restore it so the JSON carries the "Z" suffix.
            entity.Property(x => x.SearchedAt)
                .HasConversion(v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            entity.HasIndex(x => x.SearchedAt);
            entity.HasIndex(x => x.Vin).IsUnique();
        });
    }
}
