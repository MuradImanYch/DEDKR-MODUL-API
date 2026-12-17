using DEDKR.Identity.WebAPI.Data.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace DEDKR.Identity.WebAPI.Common.UnitOfWorks.Concretes;

public sealed class WorkerDatabaseLock(IdentityDbContext db) : IAsyncDisposable
{
    private bool acquired;
    public async Task<bool> TryAcquireAsync(CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "DECLARE @r int; EXEC @r = sp_getapplock @Resource = 'DEDKR.Identity.ApplicationSync', @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 0; SELECT @r;";
            var result = await command.ExecuteScalarAsync(ct);
            acquired = Convert.ToInt32(result) >= 0;
            if (!acquired) await db.Database.CloseConnectionAsync();
            return acquired;
        }
        catch { await db.Database.CloseConnectionAsync(); throw; }
    }

    public async ValueTask DisposeAsync()
    {
        if (!acquired) return;
        try
        {
            if (db.Database.GetDbConnection().State == ConnectionState.Open)
            {
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandText = "EXEC sp_releaseapplock @Resource = 'DEDKR.Identity.ApplicationSync', @LockOwner = 'Session';";
                await command.ExecuteNonQueryAsync(CancellationToken.None);
            }
        }
        finally { await db.Database.CloseConnectionAsync(); acquired = false; }
    }
}
