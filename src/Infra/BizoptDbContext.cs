using BizOptimizer.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace BizOptimizer.Infra;

public class BizoptDbContext : DbContext
{
    public BizoptDbContext(DbContextOptions<BizoptDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Expense> Expenses => Set<Expense>();

    public DbSet<PriceHistory> PriceHistory => Set<PriceHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("products");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Name)
                .HasMaxLength(256)
                .IsRequired();

            entity.HasIndex(e => e.Name)
                .IsUnique();

            entity.Property(e => e.Unit)
                .HasMaxLength(32)
                .IsRequired();

            entity.Property(e => e.Coef)
                .HasPrecision(10, 4)
                .HasDefaultValue(1m);

            entity.Property(e => e.BasePrice)
                .HasPrecision(18, 2);

            entity.Property(e => e.RemoteId);

            entity.Property(e => e.Supplier)
                .HasMaxLength(256);

            entity.Property(e => e.Note)
                .HasMaxLength(1024);

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

            entity.Property(e => e.IsDeleted)
                .HasColumnType("bit")
                .HasDefaultValue(false);

            entity.Property(e => e.DeletedAt);

            entity.HasIndex(e => e.RemoteId);
            entity.HasIndex(e => e.IsDeleted);
        });

        modelBuilder.Entity<Expense>(entity =>
        {
            entity.ToTable("expenses");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Ts)
                .IsRequired();

            entity.HasIndex(e => e.Ts);

            entity.Property(e => e.Qty)
                .HasPrecision(18, 3);

            entity.Property(e => e.Unit)
                .HasMaxLength(32)
                .IsRequired();

            entity.Property(e => e.UnitPrice)
                .HasPrecision(18, 2);

            entity.Property(e => e.Coef)
                .HasPrecision(10, 4)
                .HasDefaultValue(1m);

            entity.Property(e => e.Total)
                .HasPrecision(18, 2);

            entity.Property(e => e.Source)
                .HasMaxLength(64)
                .HasDefaultValue("desktop")
                .IsRequired();

            entity.Property(e => e.RemoteId);

            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

            entity.Property(e => e.IsDeleted)
                .HasColumnType("bit")
                .HasDefaultValue(false);

            entity.Property(e => e.DeletedAt);

            entity.HasOne(e => e.Product)
                .WithMany(p => p.Expenses)
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.RemoteId);
            entity.HasIndex(e => e.IsDeleted);
        });

        modelBuilder.Entity<PriceHistory>(entity =>
        {
            entity.ToTable("price_history");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.OldPrice)
                .HasPrecision(18, 2);

            entity.Property(e => e.NewPrice)
                .HasPrecision(18, 2);

            entity.Property(e => e.OldCoef)
                .HasPrecision(10, 4)
                .HasDefaultValue(1m);

            entity.Property(e => e.NewCoef)
                .HasPrecision(10, 4)
                .HasDefaultValue(1m);

            entity.Property(e => e.Source)
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(e => e.ChangedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

            entity.HasIndex(e => e.ChangedAt);

            entity.HasOne(e => e.Product)
                .WithMany(p => p.PriceHistory)
                .HasForeignKey(e => e.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
