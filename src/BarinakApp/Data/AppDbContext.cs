using System;
using System.Collections.Generic;
using BarinakApp.Models;
using Microsoft.EntityFrameworkCore;

namespace BarinakApp.Data;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Barinak> Barinaks { get; set; }

    public virtual DbSet<Basvuru> Basvurus { get; set; }

    public virtual DbSet<Cins> Cins { get; set; }

    public virtual DbSet<Hayvan> Hayvans { get; set; }

    public virtual DbSet<HayvanDurumLog> HayvanDurumLogs { get; set; }

    public virtual DbSet<HayvanFoto> HayvanFotos { get; set; }

    public virtual DbSet<Kullanici> Kullanicis { get; set; }

    public virtual DbSet<Personel> Personels { get; set; }

    public virtual DbSet<Rol> Rols { get; set; }

    public virtual DbSet<SaglikKaydi> SaglikKaydis { get; set; }

    public virtual DbSet<Tur> Turs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Barinak>(entity =>
        {
            entity.HasKey(e => e.BarinakId).HasName("barinak_pkey");

            entity.ToTable("barinak");

            entity.HasIndex(e => e.Ad, "barinak_ad_key").IsUnique();

            entity.Property(e => e.BarinakId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("barinak_id");
            entity.Property(e => e.Ad)
                .HasMaxLength(100)
                .HasColumnName("ad");
            entity.Property(e => e.Adres)
                .HasMaxLength(255)
                .HasColumnName("adres");
            entity.Property(e => e.Kapasite).HasColumnName("kapasite");
        });

        modelBuilder.Entity<Basvuru>(entity =>
        {
            entity.HasKey(e => e.BasvuruId).HasName("basvuru_pkey");

            entity.ToTable("basvuru");

            entity.HasIndex(e => e.DegerlendirenId, "idx_basvuru_degerlendiren");

            entity.HasIndex(e => e.HayvanId, "idx_basvuru_hayvan");

            entity.HasIndex(e => e.KullaniciId, "idx_basvuru_kullanici");

            entity.HasIndex(e => new { e.HayvanId, e.KullaniciId }, "uq_basvuru_tek_bekleyen")
                .IsUnique()
                .HasFilter("((durum)::text = 'Beklemede'::text)");

            entity.HasIndex(e => e.HayvanId, "uq_basvuru_tek_onay")
                .IsUnique()
                .HasFilter("((durum)::text = 'Onaylandı'::text)");

            entity.Property(e => e.BasvuruId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("basvuru_id");
            entity.Property(e => e.DegerlendirenId).HasColumnName("degerlendiren_id");
            entity.Property(e => e.Durum)
                .HasMaxLength(20)
                .HasDefaultValueSql("'Beklemede'::character varying")
                .HasColumnName("durum");
            entity.Property(e => e.HayvanId).HasColumnName("hayvan_id");
            entity.Property(e => e.KullaniciId).HasColumnName("kullanici_id");
            entity.Property(e => e.Tarih)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("tarih");

            entity.HasOne(d => d.Degerlendiren).WithMany(p => p.Basvurus)
                .HasForeignKey(d => d.DegerlendirenId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("basvuru_degerlendiren_id_fkey");

            entity.HasOne(d => d.Hayvan).WithMany(p => p.Basvurus)
                .HasForeignKey(d => d.HayvanId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("basvuru_hayvan_id_fkey");

            entity.HasOne(d => d.Kullanici).WithMany(p => p.Basvurus)
                .HasForeignKey(d => d.KullaniciId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("basvuru_kullanici_id_fkey");
        });

        modelBuilder.Entity<Cins>(entity =>
        {
            entity.HasKey(e => e.CinsId).HasName("cins_pkey");

            entity.ToTable("cins");

            entity.HasIndex(e => e.TurId, "idx_cins_tur");

            entity.HasIndex(e => new { e.TurId, e.Ad }, "uq_cins_tur_ad").IsUnique();

            entity.Property(e => e.CinsId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("cins_id");
            entity.Property(e => e.Ad)
                .HasMaxLength(50)
                .HasColumnName("ad");
            entity.Property(e => e.TurId).HasColumnName("tur_id");

            entity.HasOne(d => d.Tur).WithMany(p => p.Cins)
                .HasForeignKey(d => d.TurId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("cins_tur_id_fkey");
        });

        modelBuilder.Entity<Hayvan>(entity =>
        {
            entity.HasKey(e => e.HayvanId).HasName("hayvan_pkey");

            entity.ToTable("hayvan");

            entity.HasIndex(e => e.BarinakId, "idx_hayvan_barinak");

            entity.HasIndex(e => e.CinsId, "idx_hayvan_cins");

            entity.Property(e => e.HayvanId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("hayvan_id");
            entity.Property(e => e.Ad)
                .HasMaxLength(50)
                .HasColumnName("ad");
            entity.Property(e => e.BarinakId).HasColumnName("barinak_id");
            entity.Property(e => e.CinsId).HasColumnName("cins_id");
            entity.Property(e => e.Cinsiyet)
                .HasMaxLength(1)
                .HasColumnName("cinsiyet");
            entity.Property(e => e.DogumTarihi).HasColumnName("dogum_tarihi");
            entity.Property(e => e.Durum)
                .HasMaxLength(20)
                .HasDefaultValueSql("'Sahiplendirilebilir'::character varying")
                .HasColumnName("durum");

            entity.HasOne(d => d.Barinak).WithMany(p => p.Hayvans)
                .HasForeignKey(d => d.BarinakId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("hayvan_barinak_id_fkey");

            entity.HasOne(d => d.Cins).WithMany(p => p.Hayvans)
                .HasForeignKey(d => d.CinsId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("hayvan_cins_id_fkey");
        });

        modelBuilder.Entity<HayvanDurumLog>(entity =>
        {
            entity.HasKey(e => e.LogId).HasName("hayvan_durum_log_pkey");

            entity.ToTable("hayvan_durum_log");

            entity.HasIndex(e => e.HayvanId, "idx_log_hayvan");

            entity.Property(e => e.LogId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("log_id");
            entity.Property(e => e.DegisimZamani)
                .HasDefaultValueSql("now()")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("degisim_zamani");
            entity.Property(e => e.EskiDurum)
                .HasMaxLength(20)
                .HasColumnName("eski_durum");
            entity.Property(e => e.HayvanId).HasColumnName("hayvan_id");
            entity.Property(e => e.YeniDurum)
                .HasMaxLength(20)
                .HasColumnName("yeni_durum");

            entity.HasOne(d => d.Hayvan).WithMany(p => p.HayvanDurumLogs)
                .HasForeignKey(d => d.HayvanId)
                .HasConstraintName("hayvan_durum_log_hayvan_id_fkey");
        });

        modelBuilder.Entity<HayvanFoto>(entity =>
        {
            entity.HasKey(e => e.FotoId).HasName("hayvan_foto_pkey");

            entity.ToTable("hayvan_foto");

            entity.HasIndex(e => new { e.HayvanId, e.Url }, "uq_hayvan_foto").IsUnique();

            entity.Property(e => e.FotoId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("foto_id");
            entity.Property(e => e.HayvanId).HasColumnName("hayvan_id");
            entity.Property(e => e.Url)
                .HasMaxLength(500)
                .HasColumnName("url");

            entity.HasOne(d => d.Hayvan).WithMany(p => p.HayvanFotos)
                .HasForeignKey(d => d.HayvanId)
                .HasConstraintName("hayvan_foto_hayvan_id_fkey");
        });

        modelBuilder.Entity<Kullanici>(entity =>
        {
            entity.HasKey(e => e.KullaniciId).HasName("kullanici_pkey");

            entity.ToTable("kullanici");

            entity.HasIndex(e => e.RolId, "idx_kullanici_rol");

            entity.HasIndex(e => e.Email, "kullanici_email_key").IsUnique();

            entity.Property(e => e.KullaniciId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("kullanici_id");
            entity.Property(e => e.Ad)
                .HasMaxLength(50)
                .HasColumnName("ad");
            entity.Property(e => e.Email)
                .HasMaxLength(255)
                .HasColumnName("email");
            entity.Property(e => e.RolId).HasColumnName("rol_id");
            entity.Property(e => e.SifreHash)
                .HasMaxLength(255)
                .HasColumnName("sifre_hash");
            entity.Property(e => e.Soyad)
                .HasMaxLength(50)
                .HasColumnName("soyad");
            entity.Property(e => e.Telefon)
                .HasMaxLength(20)
                .HasColumnName("telefon");

            entity.HasOne(d => d.Rol).WithMany(p => p.Kullanicis)
                .HasForeignKey(d => d.RolId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("kullanici_rol_id_fkey");
        });

        modelBuilder.Entity<Personel>(entity =>
        {
            entity.HasKey(e => e.KullaniciId).HasName("personel_pkey");

            entity.ToTable("personel");

            entity.HasIndex(e => e.BarinakId, "idx_personel_barinak");

            entity.Property(e => e.KullaniciId)
                .ValueGeneratedNever()
                .HasColumnName("kullanici_id");
            entity.Property(e => e.BarinakId).HasColumnName("barinak_id");
            entity.Property(e => e.Gorev)
                .HasMaxLength(50)
                .HasColumnName("gorev");

            entity.HasOne(d => d.Barinak).WithMany(p => p.Personels)
                .HasForeignKey(d => d.BarinakId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("personel_barinak_id_fkey");

            entity.HasOne(d => d.Kullanici).WithOne(p => p.Personel)
                .HasForeignKey<Personel>(d => d.KullaniciId)
                .HasConstraintName("personel_kullanici_id_fkey");
        });

        modelBuilder.Entity<Rol>(entity =>
        {
            entity.HasKey(e => e.RolId).HasName("rol_pkey");

            entity.ToTable("rol");

            entity.HasIndex(e => e.Ad, "rol_ad_key").IsUnique();

            entity.Property(e => e.RolId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("rol_id");
            entity.Property(e => e.Ad)
                .HasMaxLength(30)
                .HasColumnName("ad");
        });

        modelBuilder.Entity<SaglikKaydi>(entity =>
        {
            entity.HasKey(e => e.KayitId).HasName("saglik_kaydi_pkey");

            entity.ToTable("saglik_kaydi");

            entity.HasIndex(e => e.HayvanId, "idx_saglik_hayvan");

            entity.Property(e => e.KayitId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("kayit_id");
            entity.Property(e => e.Aciklama).HasColumnName("aciklama");
            entity.Property(e => e.HayvanId).HasColumnName("hayvan_id");
            entity.Property(e => e.Tarih)
                .HasDefaultValueSql("CURRENT_DATE")
                .HasColumnName("tarih");
            entity.Property(e => e.Tip)
                .HasMaxLength(20)
                .HasColumnName("tip");

            entity.HasOne(d => d.Hayvan).WithMany(p => p.SaglikKaydis)
                .HasForeignKey(d => d.HayvanId)
                .HasConstraintName("saglik_kaydi_hayvan_id_fkey");
        });

        modelBuilder.Entity<Tur>(entity =>
        {
            entity.HasKey(e => e.TurId).HasName("tur_pkey");

            entity.ToTable("tur");

            entity.HasIndex(e => e.Ad, "tur_ad_key").IsUnique();

            entity.Property(e => e.TurId)
                .UseIdentityAlwaysColumn()
                .HasColumnName("tur_id");
            entity.Property(e => e.Ad)
                .HasMaxLength(30)
                .HasColumnName("ad");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
