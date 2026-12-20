using System;
using System.IO;
using System.Linq;
using AbonelikTakip.Entities;
using Microsoft.EntityFrameworkCore;

namespace AbonelikTakip.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Kategori> Kategoriler { get; set; }
        public DbSet<OdemeKalemi> OdemeKalemleri { get; set; }
        public DbSet<Abonelik> Abonelikler { get; set; }
        public DbSet<Fatura> Faturalar { get; set; }
        public DbSet<TaksitliOdeme> TaksitliOdemeler { get; set; }
        public DbSet<OdemeKaydi> OdemeKayitlari { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                string dbYolu = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "abonelik_takip.db");
                optionsBuilder.UseSqlite($"Data Source={dbYolu}");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OdemeKalemi>()
                .HasDiscriminator<string>("OdemeTipi")
                .HasValue<Abonelik>("Abonelik")
                .HasValue<Fatura>("Fatura")
                .HasValue<TaksitliOdeme>("TaksitliOdeme");

            modelBuilder.Entity<OdemeKalemi>()
                .HasOne(o => o.Kategori)
                .WithMany(k => k.OdemeKalemleri)
                .HasForeignKey(o => o.KategoriId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OdemeKaydi>()
                .HasOne(k => k.OdemeKalemi)
                .WithMany(o => o.OdemeKayitlari)
                .HasForeignKey(k => k.OdemeKalemiId)
                .OnDelete(DeleteBehavior.Cascade);
        }

        public void VeritabaniniHazirla()
        {
            Database.EnsureCreated();

            if (!Kategoriler.Any())
            {
                Kategoriler.Add(new Kategori("Eğlence", "Dizi, müzik ve oyun abonelikleri"));
                Kategoriler.Add(new Kategori("Faturalar", "Elektrik, su, doğalgaz ve internet"));
                Kategoriler.Add(new Kategori("Eğitim", "Kurs, kitap ve yazılım abonelikleri"));
                Kategoriler.Add(new Kategori("Alışveriş ve Taksit", "Kredi kartı ve taksitli harcamalar"));
                Kategoriler.Add(new Kategori("Diğer", "Diğer düzenli ödemeler"));
                SaveChanges();
            }
        }
    }
}
