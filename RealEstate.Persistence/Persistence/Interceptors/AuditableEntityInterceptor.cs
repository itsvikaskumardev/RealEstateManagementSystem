using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RealEstate.Application.Common.Interfaces;
using RealEstate.Domain.Common;

namespace RealEstate.Infrastructure.Persistence.Interceptors
{
    public class AuditableEntityInterceptor(ICurrentUserService currentUserService) : SaveChangesInterceptor
    {
        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            UpdateEntities(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
        {
            UpdateEntities(eventData.Context);
            return base.SavingChangesAsync(eventData, result, ct);
        }

        public void UpdateEntities(DbContext? context)
        {
            if (context == null) return;

            var now = DateTime.UtcNow;
            var actorId = currentUserService.UserId;

            foreach (var entry in context.ChangeTracker.Entries<BaseAuditableEntity>())
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreatedAt = now;
                    entry.Entity.CreatedBy ??= actorId;
                }

                if (entry.State is EntityState.Added or EntityState.Modified)
                {
                    entry.Entity.ModifiedAt = now;
                    entry.Entity.ModifiedBy = actorId;
                }
            }
        }
    }
}
