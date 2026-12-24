using Microsoft.EntityFrameworkCore;

namespace OrdersApi.Data;

public class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(order =>
        {
            order.ToTable("Orders");
            order.Property(o => o.Reference).HasMaxLength(50);
            order.Property(o => o.Status).HasMaxLength(20).IsUnicode(false);
            order.Property(o => o.Total).HasPrecision(18, 2);
            // La base no guarda la zona horaria: sin esto, las fechas leídas saldrían sin la "Z" de UTC.
            order.Property(o => o.CreatedAt)
                .HasConversion(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
            // Última barrera contra duplicados, aunque dos solicitudes lleguen a la vez.
            order.HasIndex(o => new { o.CustomerId, o.Reference }).IsUnique();
            order.HasIndex(o => new { o.CustomerId, o.CreatedAt, o.Id }).IsDescending(false, true, true);
        });

        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.Username).HasMaxLength(50);
            user.Property(u => u.FullName).HasMaxLength(100);
            user.Property(u => u.PasswordHash).HasMaxLength(200).IsUnicode(false);
            user.HasIndex(u => u.Username).IsUnique();
        });

        modelBuilder.Entity<IdempotencyKey>(key =>
        {
            key.ToTable("IdempotencyKeys");
            key.HasKey(c => new { c.CustomerId, c.Key });
            key.Property(c => c.Key).HasMaxLength(100);
            key.Property(c => c.RequestHash).HasMaxLength(64).IsUnicode(false);
            key.HasOne(c => c.Order).WithMany().HasForeignKey(c => c.OrderId);
        });
    }
}
