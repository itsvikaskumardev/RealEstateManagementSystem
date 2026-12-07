using Shared.Cqrs.Abstractions;
using Shared.Cqrs.Handlers;
using RealEstate.Application.Common.Builders;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace RealEstate.Application.Buyer.Queries
{
    public record GetTransactionInvoiceHtmlQuery(Guid TransactionId) : IQuery<string?>;

    public class GetTransactionInvoiceHtmlQueryHandler(IDispatcher dispatcher) : IQueryHandler<GetTransactionInvoiceHtmlQuery, string?>
    {
        public async Task<string?> HandleAsync(GetTransactionInvoiceHtmlQuery request, CancellationToken ct)
        {
            var details = await dispatcher.QueryAsync<GetTransactionInvoiceDetailsQuery, InvoiceDetailsDto?>(new GetTransactionInvoiceDetailsQuery(request.TransactionId), ct);

            if (details == null)
                return null;

            return InvoiceHtmlBuilder.Build(details);
        }
    }
}
