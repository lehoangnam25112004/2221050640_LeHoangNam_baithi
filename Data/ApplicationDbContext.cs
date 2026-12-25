using _2221050640_baithi.Models;
using Microsoft.EntityFrameworkCore;

namespace _2221050640_baithi.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<ChuanDauRa> ChuanDauRa => Set<ChuanDauRa>();
    public DbSet<KetQuaDanhGia> KetQuaDanhGia => Set<KetQuaDanhGia>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ChuanDauRa>(entity =>
        {
            entity.ToTable("ChuanDauRa");
            entity.HasIndex(item => item.MaChuan).IsUnique();
        });

        modelBuilder.Entity<KetQuaDanhGia>(entity =>
        {
            entity.ToTable("KetQuaDanhGia");
            entity.Property(item => item.MaSinhVien).UseCollation("NOCASE");
            entity.HasIndex(item => new { item.MaSinhVien, item.ChuanDauRaId }).IsUnique();
            entity.HasOne(item => item.ChuanDauRa)
                .WithMany(item => item.KetQuaDanhGias)
                .HasForeignKey(item => item.ChuanDauRaId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();
        });
    }
}
