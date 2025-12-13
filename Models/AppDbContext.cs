using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Models;

namespace WebApplication4.Models
{
    // Nếu User của bạn kế thừa từ IdentityUser<string>
    // thì nên chỉ rõ cả Role và key type như dưới:
    public class AppDbContext : IdentityDbContext<User, IdentityRole, string>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // DbSets
        public DbSet<Room> Rooms { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<RoomFeature> RoomFeatures { get; set; }
        public DbSet<RoomFeatureMap> RoomFeatureMaps { get; set; }
        public DbSet<RoomException> RoomExceptions { get; set; }
        public DbSet<Equipment> Equipment { get; set; }
        public DbSet<EquipmentLog> EquipmentLogs { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<ContactMessage> ContactMessages { get; set; }
        public DbSet<ActivityLog> ActivityLogs { get; set; }
        public DbSet<UserRole> UserRole { get; set; }   // nếu là entity riêng của bạn
        public DbSet<Expense> Expenses { get; set; }
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<PromoCode> PromoCodes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ===== Decimal precision settings =====
            modelBuilder.Entity<Room>()
                .Property(r => r.PricePerHour)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Booking>()
                .Property(b => b.TotalPrice)
                .HasColumnType("decimal(18,2)");
            // ======================================


            // ===== RoomFeatureMap: many-to-many =====
            modelBuilder.Entity<RoomFeatureMap>(entity =>
            {
                entity.HasKey(rf => new { rf.RoomId, rf.FeatureId });

                entity.HasOne(rf => rf.Room)
                      .WithMany(r => r.RoomFeatures)
                      .HasForeignKey(rf => rf.RoomId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(rf => rf.Feature)
                      .WithMany(f => f.RoomFeatures)
                      .HasForeignKey(rf => rf.FeatureId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
            // ======================================


            // ===== Booking =====
            modelBuilder.Entity<Booking>(entity =>
            {
                entity.HasOne(b => b.User)
                      .WithMany(u => u.Bookings)
                      .HasForeignKey(b => b.UserId)
                      .IsRequired();

                entity.HasOne(b => b.Room)
                      .WithMany(r => r.Bookings)
                      .HasForeignKey(b => b.RoomId)
                      .IsRequired();
            });
            // ======================================


            // ===== ContactMessage: SetNull FK =====
            modelBuilder.Entity<ContactMessage>(entity =>
            {
                entity.Property(cm => cm.UserId).IsRequired(false);
                entity.HasOne(cm => cm.User)
                      .WithMany(u => u.ContactMessages)
                      .HasForeignKey(cm => cm.UserId)
                      .OnDelete(DeleteBehavior.SetNull);
            });
            // ======================================


            // ===== ActivityLog: SetNull FK =====
            modelBuilder.Entity<ActivityLog>(entity =>
            {
                entity.Property(al => al.UserId).IsRequired(false);
                entity.HasOne(al => al.User)
                      .WithMany(u => u.ActivityLogs)
                      .HasForeignKey(al => al.UserId)
                      .OnDelete(DeleteBehavior.SetNull);
            });
            // ======================================
        }
    }
}
