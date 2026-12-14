using Microsoft.EntityFrameworkCore;
using BoardMate.Models;

namespace BoardMate.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(
            DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<Bed> Beds { get; set; }
        public DbSet<Tenant> Tenants { get; set; }
        public DbSet<BedAssignment> BedAssignments { get; set; }
        public DbSet<MeterReading> MeterReadings { get; set; }
        public DbSet<Bill> Bills { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Notice> Notices { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<RoomPlan> RoomPlans { get; set; }
        public DbSet<Setting> Settings { get; set; }

        protected override void ConfigureConventions(
            ModelConfigurationBuilder configurationBuilder)
        {
            // Peso amounts and meter readings are saved with 2 decimal places
            configurationBuilder.Properties<decimal>().HavePrecision(12, 2);
        }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(u => u.Id);
                // Usernames must be unique
                entity.HasIndex(u => u.Username)
                    .IsUnique();
            });

            modelBuilder.Entity<Room>(entity =>
            {
                entity.HasKey(r => r.Id);
                // Room numbers must be unique
                entity.HasIndex(r => r.RoomNumber)
                    .IsUnique();
            });

            modelBuilder.Entity<Bed>(entity =>
            {
                entity.HasKey(b => b.Id);
                // A room cannot have two beds with the same label
                entity.HasIndex(b => new { b.RoomId, b.BedLabel })
                    .IsUnique();
                entity.HasOne<Room>()
                    .WithMany()
                    .HasForeignKey(b => b.RoomId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Tenant>(entity =>
            {
                entity.HasKey(t => t.Id);
                entity.HasOne<Bed>()
                    .WithMany()
                    .HasForeignKey(t => t.BedId)
                    .OnDelete(DeleteBehavior.Restrict);
                // Deleting a login account only unlinks it from the tenant record
                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(t => t.UserId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(t => t.GuardianUserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<BedAssignment>(entity =>
            {
                entity.HasKey(a => a.Id);
                entity.HasOne<Tenant>()
                    .WithMany()
                    .HasForeignKey(a => a.TenantId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<Bed>()
                    .WithMany()
                    .HasForeignKey(a => a.BedId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<MeterReading>(entity =>
            {
                entity.HasKey(r => r.Id);
                // One reading per room per month
                entity.HasIndex(r => new { r.RoomId, r.Year, r.Month })
                    .IsUnique();
                entity.HasOne<Room>()
                    .WithMany()
                    .HasForeignKey(r => r.RoomId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(r => r.RecordedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Bill>(entity =>
            {
                entity.HasKey(b => b.Id);
                entity.HasIndex(b => new { b.TenantId, b.Year, b.Month });
                entity.HasOne<Tenant>()
                    .WithMany()
                    .HasForeignKey(b => b.TenantId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<Room>()
                    .WithMany()
                    .HasForeignKey(b => b.MoveOutRoomId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Payment>(entity =>
            {
                entity.HasKey(p => p.Id);
                // Receipt numbers must be unique
                entity.HasIndex(p => p.ReceiptNumber)
                    .IsUnique();
                entity.HasOne<Tenant>()
                    .WithMany()
                    .HasForeignKey(p => p.TenantId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<Bill>()
                    .WithMany()
                    .HasForeignKey(p => p.BillId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(p => p.ReceivedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Notice>(entity =>
            {
                entity.HasKey(n => n.Id);
                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(n => n.PostedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Notification>(entity =>
            {
                entity.HasKey(n => n.Id);
                // Deleting a user account also deletes the user's notifications
                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(n => n.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<RoomPlan>(entity =>
            {
                entity.HasKey(p => p.Id);
                // One plan per room
                entity.HasIndex(p => p.RoomId)
                    .IsUnique();
                entity.HasOne<Room>()
                    .WithMany()
                    .HasForeignKey(p => p.RoomId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(p => p.UpdatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Setting>(entity =>
            {
                entity.HasKey(s => s.Id);
            });
        }
    }
}
