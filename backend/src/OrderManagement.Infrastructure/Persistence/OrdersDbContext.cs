using Microsoft.EntityFrameworkCore;
using OrderManagement.Domain.Orders;
using OrderManagement.Domain.Users;

namespace OrderManagement.Infrastructure.Persistence;

public class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(order =>
        {
            order.Property(o => o.Reference).HasMaxLength(Order.MaxReferenceLength);
            order.Property(o => o.Status).HasMaxLength(20);
            order.Property(o => o.Total).HasPrecision(18, 2);
            // Columna xmin: PostgreSQL ya la tiene en toda tabla. Equivale a rowversion de SQL Server.
            order.Property(o => o.Version).IsRowVersion();
            // Última barrera contra duplicados, aunque dos solicitudes lleguen a la vez.
            order.HasIndex(o => new { o.CustomerId, o.Reference }).IsUnique();
            order.HasIndex(o => new { o.CustomerId, o.CreatedAt, o.Id }).IsDescending(false, true, true);
        });

        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Username).HasMaxLength(50);
            user.Property(u => u.FullName).HasMaxLength(User.MaxFullNameLength);
            user.Property(u => u.PasswordHash).HasMaxLength(200);
            user.Property(u => u.Role).HasMaxLength(20);
            user.HasIndex(u => u.Username).IsUnique();
            user.ToTable(table => table.HasCheckConstraint(
                "ck_users_role",
                "(role = 'Admin' AND customer_id IS NULL) OR (role = 'Customer' AND customer_id IS NOT NULL)"));
        });

        modelBuilder.Entity<IdempotencyKey>(key =>
        {
            key.HasKey(c => new { c.CustomerId, c.Key });
            key.Property(c => c.Key).HasMaxLength(100);
            key.Property(c => c.RequestHash).HasMaxLength(64);
            key.HasOne(c => c.Order).WithMany().HasForeignKey(c => c.OrderId);
        });
    }
}
