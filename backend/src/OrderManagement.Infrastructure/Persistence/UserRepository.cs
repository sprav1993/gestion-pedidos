using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Users;
using OrderManagement.Domain.Users;

namespace OrderManagement.Infrastructure.Persistence;

public class UserRepository(OrdersDbContext db) : IUserRepository
{
    public async Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct) =>
        await db.Users
            .AsNoTracking()
            .OrderBy(u => u.Username)
            .Select(u => new UserDto(u.Id, u.Username, u.FullName, u.Role, u.CustomerId))
            .ToListAsync(ct);

    public Task<User?> FindByIdAsync(int id, CancellationToken ct) =>
        db.Users.SingleOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> FindByUsernameAsync(string username, CancellationToken ct) =>
        db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Username == username, ct);

    public Task<bool> AdminExistsAsync(CancellationToken ct) =>
        db.Users.AnyAsync(u => u.Role == UserRole.Admin, ct);

    public Task<bool> TryAddAsync(User user, CancellationToken ct)
    {
        db.Users.Add(user);
        return db.TrySaveUniqueAsync(ct);
    }

    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
