using Shared.Cqrs.Abstractions;
using Shared.Cqrs.Handlers;
using System.Threading;
using System.Threading.Tasks;

namespace RealEstate.Application.Auth.Commands
{
    public record LogoutCommand : ICommand<LogoutResponse>;

    public record LogoutResponse
    {
        public bool Success { get; init; }
        public string Message { get; init; } = string.Empty;
    }

    public class LogoutCommandHandler : ICommandHandler<LogoutCommand, LogoutResponse>
    {
        public Task<LogoutResponse> HandleAsync(LogoutCommand request, CancellationToken ct)
        {
            // If we needed to blacklist tokens or clear server-side session, it would go here.
            return Task.FromResult(new LogoutResponse
            {
                Success = true,
                Message = "Logged out successfully"
            });
        }
    }
}
