using Microsoft.EntityFrameworkCore;
using vize_proje_ödevi_20_.Models;

namespace vize_proje_ödevi_20_.Veri
{
    public class VeriTabaniBaglantisi : DbContext
    {
        public VeriTabaniBaglantisi(DbContextOptions<VeriTabaniBaglantisi> options) : base(options)
        {
        }

        public DbSet<Rol> Roller { get; set; }
        public DbSet<DurumReferans> Durumlar { get; set; }
        public DbSet<Kullanici> Kullanicilar { get; set; }
        public DbSet<Takim> Takimlar { get; set; }
        public DbSet<Oyuncu> Oyuncular { get; set; }
        public DbSet<Mac> Maclar { get; set; }
        public DbSet<YuklenenBelge> Belgeler { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Takim>()
                .HasOne(t => t.Durum)
                .WithMany()
                .HasForeignKey(t => t.DurumId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Oyuncu>()
                .HasOne(o => o.Takim)
                .WithMany(t => t.Oyuncular)
                .HasForeignKey(o => o.TakimId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<YuklenenBelge>()
                .HasOne(b => b.Takim)
                .WithMany(t => t.Belgeler)
                .HasForeignKey(b => b.TakimId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
