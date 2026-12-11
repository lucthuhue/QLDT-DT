using Microsoft.EntityFrameworkCore;
using QLDT_DT.Models;

namespace QLDT_DT.Data
{
    public class QLDTContext : DbContext
    {
        public QLDTContext(DbContextOptions<QLDTContext> options) : base(options)
        {
        }

        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Brand> Brands => Set<Brand>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderDetail> OrderDetails => Set<OrderDetail>();
        public DbSet<Supplier> Suppliers => Set<Supplier>();
        public DbSet<StockReceipt> StockReceipts => Set<StockReceipt>();
        public DbSet<StockReceiptDetail> StockReceiptDetails => Set<StockReceiptDetail>();

        // Sửa chữa & Mã giảm giá & Chat trực tiếp với Nhân viên
        public DbSet<RepairBranch> RepairBranches => Set<RepairBranch>();
        public DbSet<RepairService> RepairServices => Set<RepairService>();
        public DbSet<RepairRequest> RepairRequests => Set<RepairRequest>();
        public DbSet<Discount> Discounts => Set<Discount>();
        public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
        public DbSet<ChatSession> ChatSessions => Set<ChatSession>();
        public DbSet<DailyGameLog> DailyGameLogs => Set<DailyGameLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Indexes
            modelBuilder.Entity<Product>()
                .HasIndex(p => p.SKU)
                .IsUnique();

            modelBuilder.Entity<Product>()
                .HasIndex(p => p.Slug);

            modelBuilder.Entity<Order>()
                .HasIndex(o => o.OrderCode)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<Customer>()
                .HasIndex(c => c.PhoneNumber);

            modelBuilder.Entity<RepairRequest>()
                .HasIndex(r => r.RequestCode)
                .IsUnique();

            modelBuilder.Entity<RepairRequest>()
                .HasIndex(r => r.CustomerPhone);

            modelBuilder.Entity<Discount>()
                .HasIndex(d => d.Code)
                .IsUnique();

            // Relationships
            modelBuilder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Product>()
                .HasOne(p => p.Brand)
                .WithMany(b => b.Products)
                .HasForeignKey(p => p.BrandId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OrderDetail>()
                .HasOne(od => od.Order)
                .WithMany(o => o.OrderDetails)
                .HasForeignKey(od => od.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OrderDetail>()
                .HasOne(od => od.Product)
                .WithMany(p => p.OrderDetails)
                .HasForeignKey(od => od.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<StockReceiptDetail>()
                .HasOne(srd => srd.StockReceipt)
                .WithMany(sr => sr.ReceiptDetails)
                .HasForeignKey(srd => srd.StockReceiptId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RepairRequest>()
                .HasOne(r => r.Branch)
                .WithMany(b => b.RepairRequests)
                .HasForeignKey(r => r.BranchId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
