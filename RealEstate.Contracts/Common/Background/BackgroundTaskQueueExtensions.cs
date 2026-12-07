using Shared.Cqrs.Abstractions;

namespace RealEstate.Application.Common.Background
{
    public static class BackgroundTaskQueueExtensions
    {
        public static ValueTask QueueCommandAsync<TCommand>(
            this IBackgroundTaskQueue queue,
            TCommand command,
            CancellationToken ct = default)
            where TCommand : ICommand
        {
            return queue.QueueAsync(
                new BackgroundCommandTask<TCommand>((dispatcher, token) => dispatcher.SendAsync(command, token)),
                ct);
        }

        public static ValueTask QueueCommandAsync<TCommand, TResponse>(
            this IBackgroundTaskQueue queue,
            TCommand command,
            CancellationToken ct = default)
            where TCommand : ICommand<TResponse>
        {
            return queue.QueueAsync(
                new BackgroundCommandTask<TCommand>((dispatcher, token) => dispatcher.SendAsync<TCommand, TResponse>(command, token)),
                ct);
        }

        public static ValueTask QueueEmailAsync(
            this IBackgroundTaskQueue queue,
            string email,
            string subject,
            string message,
            CancellationToken ct = default)
        {
            return queue.QueueAsync(new SendEmailBackgroundTask(email, subject, message), ct);
        }
    }
}
