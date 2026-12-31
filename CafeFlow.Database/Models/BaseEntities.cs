using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CafeFlow.Database.Models;

public enum UserRole
{
    Owner,
    Manager,
    Waiter,
    Kitchen,
    Cashier,
    CustomerQR
}

public enum OrderStatus
{
    Draft,
    Submitted,
    Accepted,
    Preparing,
    Ready,
    Served,
    Completed,
    Cancelled
}

public enum OrderSource
{
    CustomerQR,
    Waiter,
    Cashier,
    Manager
}

public enum SessionStatus
{
    Available,
    Reserved,
    Occupied,
    BillingRequested,
    PaymentPending,
    Closed
}

public enum TableStatus
{
    Available,
    Reserved,
    Occupied,
    Cleaning
}

public enum PaymentMethod
{
    Cash,
    UPI,
    Card,
    Split
}

public enum PaymentStatus
{
    Pending,
    Completed,
    Failed,
    Refunded
}

public enum KitchenItemStatus
{
    Pending,
    Preparing,
    Ready,
    Served
}

public class Restaurant
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Address { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(100)]
    public string? Email { get; set; }

    [Required]
    [MaxLength(50)]
    public string Timezone { get; set; } = "UTC";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Table> Tables { get; set; } = new List<Table>();
    public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
    public ICollection<KitchenStation> KitchenStations { get; set; } = new List<KitchenStation>();
    public ICollection<MenuCategory> MenuCategories { get; set; } = new List<MenuCategory>();
    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<DiningSession> DiningSessions { get; set; } = new List<DiningSession>();
}

public class Table
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid RestaurantId { get; set; }

    [Required]
    public int TableNumber { get; set; }

    [Required]
    public int Capacity { get; set; }

    [MaxLength(100)]
    public string? Location { get; set; }

    [MaxLength(500)]
    public string? QrCodeData { get; set; }

    public TableStatus Status { get; set; } = TableStatus.Available;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Restaurant Restaurant { get; set; } = null!;
    public ICollection<DiningSession> DiningSessions { get; set; } = new List<DiningSession>();
}

public class MenuCategory
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid RestaurantId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Restaurant Restaurant { get; set; } = null!;
    public ICollection<MenuItem> Items { get; set; } = new List<MenuItem>();
}

public class MenuItem
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid RestaurantId { get; set; }

    [Required]
    public Guid CategoryId { get; set; }

    [Required]
    public Guid StationId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public bool IsAvailable { get; set; } = true;
    public int PreparationTime { get; set; } = 0;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Restaurant Restaurant { get; set; } = null!;
    public MenuCategory Category { get; set; } = null!;
    public KitchenStation Station { get; set; } = null!;
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}

public class KitchenStation
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid RestaurantId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(50)]
    public string DisplayName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Restaurant Restaurant { get; set; } = null!;
    public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}

public class User
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid RestaurantId { get; set; }

    [MaxLength(50)]
    public string? EmployeeId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    [Required]
    public UserRole Role { get; set; }

    [Required]
    [MaxLength(256)]
    public string PasswordHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Restaurant Restaurant { get; set; } = null!;
    public ICollection<DiningSession> DiningSessions { get; set; } = new List<DiningSession>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<OrderItemStatusHistory> OrderItemStatusChanges { get; set; } = new List<OrderItemStatusHistory>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

public class DiningSession
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid RestaurantId { get; set; }

    [Required]
    public Guid TableId { get; set; }

    [Required]
    public Guid WaiterId { get; set; }

    public SessionStatus Status { get; set; } = SessionStatus.Available;

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Restaurant Restaurant { get; set; } = null!;
    public Table Table { get; set; } = null!;
    public User Waiter { get; set; } = null!;
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
}

public class Order
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public string OrderNumber { get; set; } = string.Empty;

    [Required]
    public Guid RestaurantId { get; set; }

    [Required]
    public Guid SessionId { get; set; }

    [Required]
    public Guid CreatedById { get; set; }

    public OrderSource Source { get; set; } = OrderSource.Waiter;

    public OrderStatus Status { get; set; } = OrderStatus.Draft;

    [Column(TypeName = "decimal(10,2)")]
    public decimal Subtotal { get; set; } = 0;

    [Column(TypeName = "decimal(10,2)")]
    public decimal TaxTotal { get; set; } = 0;

    [Column(TypeName = "decimal(10,2)")]
    public decimal DiscountTotal { get; set; } = 0;

    [Column(TypeName = "decimal(10,2)")]
    public decimal Total { get; set; } = 0;

    [MaxLength(2000)]
    public string? SpecialInstructions { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CancelledAt { get; set; }
    public Guid? CancelledById { get; set; }
    [MaxLength(500)]
    public string? CancellationReason { get; set; }

    public Restaurant Restaurant { get; set; } = null!;
    public DiningSession Session { get; set; } = null!;
    public User CreatedBy { get; set; } = null!;
    public User? CancelledBy { get; set; }
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}

public class OrderItem
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid OrderId { get; set; }

    [Required]
    public Guid MenuItemId { get; set; }

    [Required]
    public int Quantity { get; set; } = 1;

    [Column(TypeName = "decimal(10,2)")]
    public decimal UnitPrice { get; set; } = 0;

    [Column(TypeName = "decimal(10,2)")]
    public decimal TotalPrice { get; set; } = 0;

    [MaxLength(2000)]
    public string? SpecialInstructions { get; set; }

    public KitchenItemStatus Status { get; set; } = KitchenItemStatus.Pending;

    [Required]
    public Guid StationId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Order Order { get; set; } = null!;
    public MenuItem MenuItem { get; set; } = null!;
    public KitchenStation Station { get; set; } = null!;
    public ICollection<OrderItemStatusHistory> StatusHistory { get; set; } = new List<OrderItemStatusHistory>();
}

public class OrderItemStatusHistory
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid OrderItemId { get; set; }

    [Required]
    public KitchenItemStatus FromStatus { get; set; }

    [Required]
    public KitchenItemStatus ToStatus { get; set; }

    [Required]
    public Guid ChangedById { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;

    public OrderItem OrderItem { get; set; } = null!;
    public User ChangedBy { get; set; } = null!;
}

public class Invoice
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid SessionId { get; set; }

    [Required]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Column(TypeName = "decimal(10,2)")]
    public decimal Subtotal { get; set; } = 0;

    [Column(TypeName = "decimal(10,2)")]
    public decimal TaxTotal { get; set; } = 0;

    [Column(TypeName = "decimal(10,2)")]
    public decimal DiscountTotal { get; set; } = 0;

    [Column(TypeName = "decimal(10,2)")]
    public decimal Total { get; set; } = 0;

    public string Status { get; set; } = "Draft";

    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public Guid GeneratedById { get; set; }

    public DateTime? ClosedAt { get; set; }
    public Guid? ClosedById { get; set; }

    public DiningSession Session { get; set; } = null!;
    public User GeneratedBy { get; set; } = null!;
    public User? ClosedBy { get; set; }
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

public class Payment
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid InvoiceId { get; set; }

    [Required]
    public string PaymentNumber { get; set; } = string.Empty;

    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    [Column(TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; } = 0;

    [MaxLength(100)]
    public string? ReferenceNumber { get; set; }

    [MaxLength(4)]
    public string? CardLastFour { get; set; }

    [MaxLength(100)]
    public string? UpiTransactionId { get; set; }

    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
    public Guid ProcessedById { get; set; }

    public DateTime? VerifiedAt { get; set; }
    public Guid? VerifiedById { get; set; }

    public Invoice Invoice { get; set; } = null!;
    public User ProcessedBy { get; set; } = null!;
    public User? VerifiedBy { get; set; }
    public ICollection<Refund> Refunds { get; set; } = new List<Refund>();
}

public class Refund
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid PaymentId { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; } = 0;

    [Required]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";

    public DateTime AuthorizedAt { get; set; } = DateTime.UtcNow;
    public Guid AuthorizedById { get; set; }

    public DateTime? ProcessedAt { get; set; }
    public Guid? ProcessedById { get; set; }

    public Payment Payment { get; set; } = null!;
    public User AuthorizedBy { get; set; } = null!;
    public User? ProcessedBy { get; set; }
}