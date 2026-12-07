using Microsoft.Extensions.DependencyInjection;
using RealEstate.Application.Common.Interfaces;

namespace RealEstate.Application.Common.Background
{
    public sealed class SendEmailBackgroundTask(string email, string subject, string message)
        : IBackgroundTask
    {
        public async Task ExecuteAsync(IServiceProvider serviceProvider, CancellationToken ct)
        {
            var emailService = serviceProvider.GetRequiredService<IEmailService>();
            await emailService.SendAsync(email, subject, message, ct);
        }
    }
}
