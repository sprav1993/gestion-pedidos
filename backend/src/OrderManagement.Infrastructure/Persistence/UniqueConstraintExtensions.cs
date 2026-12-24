using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace OrderManagement.Infrastructure.Persistence;

internal static class UniqueConstraintExtensions
{
    /// <returns>false si una restricción UNIQUE rechazó los datos nuevos. Cualquier otro error se propaga.</returns>
    public static async Task<bool> TrySaveNewAsync(this DbContext db, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
