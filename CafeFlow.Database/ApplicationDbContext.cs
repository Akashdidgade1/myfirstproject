using CafeFlow.Database.Models;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace CafeFlow.Database;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<Table> Tables => Set<Table>();
    public DbSet<MenuCategory> MenuCategories => Set<MenuCategory>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<KitchenStation> KitchenStations => Set<KitchenStation>();
    public DbSet<User> Users => Set<User>();
    public DbSet<DiningSession> DiningSessions => Set<DiningSession>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderItemStatusHistory> OrderItemStatusHistories => Set<OrderItemStatusHistory>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<QrSession> QrSessions => Set<QrSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Restaurant configuration
        modelBuilder.Entity<Restaurant>(entity =>
        {
            entity.HasIndex(e => e.Name).IsUnique();
        });

        // Table configuration
        modelBuilder.Entity<Table>(entity =>
        {
            entity.HasIndex(e => new { e.RestaurantId, e.TableNumber }).IsUnique();
            entity.HasOne(t => t.Restaurant)
                .WithMany(r => r.Tables)
                .HasForeignKey(t => t.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // MenuCategory configuration
        modelBuilder.Entity<MenuCategory>(entity =>
        {
            entity.HasIndex(e => new { e.RestaurantId, e.Name }).IsUnique();
            entity.HasOne(c => c.Restaurant)
                .WithMany(r => r.MenuCategories)
                .HasForeignKey(c => c.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // MenuItem configuration
        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.HasIndex(e => new { e.RestaurantId, e.Name }).IsUnique();
            entity.HasOne(i => i.Category)
                .WithMany(c => c.Items)
                .HasForeignKey(i => i.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(i => i.Station)
                .WithMany(s => s.MenuItems)
                .HasForeignKey(i => i.StationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(i => i.Restaurant)
                .WithMany(r => r.MenuItems)
                .HasForeignKey(i => i.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // KitchenStation configuration
        modelBuilder.Entity<KitchenStation>(entity =>
        {
            entity.HasIndex(e => new { e.RestaurantId, e.Name }).IsUnique();
            entity.HasOne(s => s.Restaurant)
                .WithMany(r => r.KitchenStations)
                .HasForeignKey(s => s.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // User configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.EmployeeId).IsUnique();
            entity.HasOne(u => u.Restaurant)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // DiningSession configuration
        modelBuilder.Entity<DiningSession>(entity =>
        {
            entity.HasIndex(e => new { e.RestaurantId, e.TableId, e.Status })
                .IsUnique()
                .HasFilter($"[Status] IN ({(int)SessionStatus.Reserved}, {(int)SessionStatus.Occupied}, {(int)SessionStatus.BillingRequested}, {(int)SessionStatus.PaymentPending})");
            entity.HasOne(s => s.Table)
                .WithMany(t => t.DiningSessions)
                .HasForeignKey(s => s.TableId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(s => s.Waiter)
                .WithMany(u => u.DiningSessions)
                .HasForeignKey(s => s.WaiterId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(s => s.Restaurant)
                .WithMany(r => r.DiningSessions)
                .HasForeignKey(s => s.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Order configuration
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasIndex(e => e.OrderNumber).IsUnique();
            entity.HasIndex(e => new { e.RestaurantId, e.Status });
            entity.HasOne(o => o.Session)
                .WithMany(s => s.Orders)
                .HasForeignKey(o => o.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(o => o.CreatedBy)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(o => o.Restaurant)
                .WithMany()
                .HasForeignKey(o => o.RestaurantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // OrderItem configuration
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasOne(i => i.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(i => i.MenuItem)
                .WithMany(m => m.OrderItems)
                .HasForeignKey(i => i.MenuItemId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(i => i.Station)
                .WithMany(s => s.OrderItems)
                .HasForeignKey(i => i.StationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItemStatusHistory>(entity =>
        {
            entity.HasOne(history => history.OrderItem)
                .WithMany(item => item.StatusHistory)
                .HasForeignKey(history => history.OrderItemId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(history => history.ChangedBy)
                .WithMany(user => user.OrderItemStatusChanges)
                .HasForeignKey(history => history.ChangedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Invoice configuration
        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.HasIndex(e => e.InvoiceNumber).IsUnique();
            entity.HasIndex(e => new { e.SessionId }).IsUnique();
            entity.HasOne(i => i.Session)
                .WithMany(s => s.Invoices)
                .HasForeignKey(i => i.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(i => i.GeneratedBy)
                .WithMany(u => u.Invoices)
                .HasForeignKey(i => i.GeneratedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Payment configuration
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasIndex(e => e.PaymentNumber).IsUnique();
            entity.HasIndex(e => e.ReferenceNumber);
            entity.HasOne(p => p.Invoice)
                .WithMany(i => i.Payments)
                .HasForeignKey(p => p.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(p => p.ProcessedBy)
                .WithMany(u => u.Payments)
                .HasForeignKey(p => p.ProcessedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Refund configuration
        modelBuilder.Entity<Refund>(entity =>
        {
            entity.HasOne(r => r.Payment)
                .WithMany(p => p.Refunds)
                .HasForeignKey(r => r.PaymentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(r => r.AuthorizedBy)
                .WithMany()
                .HasForeignKey(r => r.AuthorizedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // QR Session entity (for CustomerQR ordering)
        modelBuilder.Entity<QrSession>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => new { e.TableId, e.Expiry });
            entity.HasOne(e => e.Table)
                .WithMany()
                .HasForeignKey(e => e.TableId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Restaurant)
                .WithMany()
                .HasForeignKey(e => e.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}

public class QrSession
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public string Token { get; set; } = string.Empty;

    [Required]
    public Guid TableId { get; set; }

    [Required]
    public Guid RestaurantId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime Expiry { get; set; }
    public bool IsActive { get; set; } = true;

    public Table Table { get; set; } = null!;
    public Restaurant Restaurant { get; set; } = null!;
}