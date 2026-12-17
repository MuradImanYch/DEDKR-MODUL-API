using DEDKR.Identity.WebAPI.Data.Contexts;
using Microsoft.EntityFrameworkCore;
using DEDKR.Identity.WebAPI.DTOs.Application;
using DEDKR.Identity.WebAPI.Services.Abstracts;
using DEDKR.Identity.WebAPI.Services.Concretes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DEDKR.Identity.WebAPI.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/v1/applications")]
    public sealed class ApplicationsController(
        IApplicationService applicationService, IdentityDbContext db, IOutboxMessageService outbox, ICurrentUserService current)
        : ControllerBase
    {
        [Authorize(Policy = "ManageApplications")]
        [HttpPost("store")]
        public async Task<IActionResult> Store(
            [FromBody] ApplicationStoreDTO dto,
            CancellationToken cancellationToken)
        {
            var application =
                await applicationService.StoreAsync(
                    dto,
                    cancellationToken);

            return Accepted(application);
        }

        [Authorize(Policy = "ManageApplications")]
        [HttpPut("update/{uid:guid}")]
        public async Task<IActionResult> Update(
            Guid uid,
            [FromBody] ApplicationUpdateDTO dto,
            CancellationToken cancellationToken)
        {
            var application =
                await applicationService.UpdateAsync(
                    uid,
                    dto,
                    cancellationToken);

            return Accepted(application);
        }

        [Authorize(Policy = "ManageApplications")]
        [HttpDelete("destroy/{uid:guid}")]
        public async Task<IActionResult> Delete(
            Guid uid,
            CancellationToken cancellationToken)
        {
            await applicationService.DeleteAsync(
                uid,
                cancellationToken);

            return Accepted();
        }

        [Authorize(Policy = "ManageApplications")]
        [HttpGet("show-all")]
        public async Task<IActionResult> GetAll(
            CancellationToken cancellationToken)
        {
            return Ok(
                await applicationService.GetAllAsync(
                    cancellationToken));
        }

        [HttpGet("options")]
        [Authorize(Policy = "ViewApplicationOptions")]
        public async Task<ActionResult<List<ApplicationOptionDTO>>> GetOptions(
             CancellationToken cancellationToken)
        {
            return Ok(
                await applicationService.GetOptionsAsync(
                    cancellationToken));
        }

        [Authorize(Policy = "ManageApplications")]
        [HttpGet("show/{uid:guid}")]
        public async Task<IActionResult> GetByUid(
            Guid uid,
            CancellationToken cancellationToken)
        {
            var application =
                await applicationService.GetByUidAsync(
                    uid,
                    cancellationToken);

            return application is null
                ? NotFound()
                : Ok(application);
        }

        [Authorize(Policy = "ManageApplications")]
        [HttpGet("sync-status/{uid:guid}")]
        public async Task<IActionResult> SyncStatus(Guid uid, CancellationToken ct)
        {
            var app = await db.Applications.AsNoTracking().SingleOrDefaultAsync(a => a.Uid == uid, ct);
            if (app is null) return NotFound();
            var messages = await db.OutboxMessages.AsNoTracking().Where(m => m.ApplicationId == uid)
                .OrderByDescending(m => m.CreatedAt).Take(20)
                .Select(m => new { m.Uid, m.Operation, m.ApplicationVersion, m.RetryCount, m.NextRetryAt, m.ProcessedAt, m.Error }).ToListAsync(ct);
            return Ok(new { app.Uid, app.IsDeleted, app.SynchronizationStatus, app.SynchronizationError, app.Version, app.SynchronizedVersion, messages });
        }

        [Authorize(Policy = "ManageApplications")]
        [HttpPost("retry/{uid:guid}")]
        public async Task<IActionResult> Retry(Guid uid, CancellationToken ct)
        {
            await using var syncLock = new DEDKR.Identity.WebAPI.Common.UnitOfWorks.Concretes.WorkerDatabaseLock(db);
            if (!await syncLock.TryAcquireAsync(ct)) return Conflict("Synchronization is running. Try again.");
            var app = await db.Applications.AsNoTracking().SingleOrDefaultAsync(a => a.Uid == uid, ct);
            if (app is null) return NotFound();
            var updated = await db.OutboxMessages.Where(m => m.ApplicationId == uid && m.ApplicationVersion == app.Version && m.ProcessedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.RetryCount, 0).SetProperty(m => m.NextRetryAt, DateTimeOffset.UtcNow), ct);
            return updated == 0 ? Conflict("No pending operation.") : Accepted();
        }

        [Authorize(Policy = "ManageApplications")]
        [HttpPost("reconcile/{uid:guid}")]
        public async Task<IActionResult> Reconcile(Guid uid, CancellationToken ct)
        {
            var app = await db.Applications.SingleOrDefaultAsync(a => a.Uid == uid && !a.IsDeleted, ct);
            if (app is null) return NotFound();
            if (app.SynchronizationStatus != Enums.SynchronizationStatus.Synchronized)
                return Conflict("Only synchronized applications can be reconciled. Use retry for failed operations.");
            app.Version++;
            app.SynchronizationStatus = Enums.SynchronizationStatus.Pending;
            app.LastModifiedAt = DateTimeOffset.UtcNow;
            app.LastModifiedBy = current.Uid;
            await outbox.EnqueueAsync(app, Enums.ApplicationOperation.Update, ct);
            await db.SaveChangesAsync(ct);
            return Accepted();
        }

        [HttpGet("me")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> GetMyApplications(
            [FromServices] KeycloakPortalCatalog portalCatalog,
            CancellationToken cancellationToken)
        {
            return Ok(await portalCatalog.GetMyApplicationsAsync(cancellationToken));
        }

        [Authorize(Policy = "ManageApplications")]
        [HttpPost("import/{clientId}")]
        public async Task<IActionResult> Import(
            string clientId,
            CancellationToken cancellationToken)
        {
            var application =
                await applicationService.ImportAsync(
                    clientId,
                    cancellationToken);

            return CreatedAtAction(
                nameof(GetByUid),
                new { uid = application.Uid },
                application);
        }

        [Authorize(Policy = "ManageApplications")]
        [HttpPost("adopt/{uid:guid}")]
        public async Task<IActionResult> Adopt(
    Guid uid,
    CancellationToken cancellationToken)
        {
            var application =
                await applicationService.AdoptAsync(
                    uid,
                    cancellationToken);

            return Accepted(application);
        }

    }
}