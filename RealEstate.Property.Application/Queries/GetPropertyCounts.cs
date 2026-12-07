using Shared.Cqrs.Abstractions;
using Shared.Cqrs.Handlers;
using RealEstate.Application.Common.Interfaces;
using RealEstate.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace RealEstate.Application.Property.Queries
{

    public record GetPropertyCountsQuery : IQuery<Dictionary<string, int>>;

    public class GetPropertyCountsQueryHandler(IApplicationDbContext dbContext)
        : IQueryHandler<GetPropertyCountsQuery, Dictionary<string, int>>
    {
        public async Task<Dictionary<string, int>> HandleAsync(
            GetPropertyCountsQuery request,
            CancellationToken ct)
        {
            var counts = await dbContext.Properties
                .Where(p => p.Status == PropertyStatus.Sale && p.IsActive && !p.IsDeleted)
                .GroupBy(p => p.PropertyType)
                .Select(g => new { PropertyType = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            return counts.ToDictionary(
                x => x.PropertyType.ToString(),
                x => x.Count);
        }
    }
}
