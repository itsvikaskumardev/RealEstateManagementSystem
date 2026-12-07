using Microsoft.EntityFrameworkCore;
using NSubstitute;
using RealEstate.Application.Auth.Commands;
using RealEstate.Application.Common.Background;
using RealEstate.Application.Common.Exceptions;
using RealEstate.Application.Common.Interfaces;
using RealEstate.Domain.Entities;
using RealEstate.Domain.Enums;
using RealEstate.Infrastructure.Persistence;
using Xunit;

namespace RealEstate.UnitTests
{
    public class RegisterUserCommandHandlerTests
    {
        private static ApplicationDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options;
            return new ApplicationDbContext(options);
        }

        [Fact]
        public async Task HandleAsync_NewUser_PersistsUserAndQueuesVerificationEmail()
        {
            await using var dbContext = CreateDbContext();
            var hasher = Substitute.For<IPasswordHasher>();
            hasher.Hash("secret123").Returns("hashed-secret");

            var queue = Substitute.For<IBackgroundTaskQueue>();
            queue.QueueAsync(Arg.Any<IBackgroundTask>(), Arg.Any<CancellationToken>())
                .Returns(ValueTask.CompletedTask);

            var handler = new RegisterUserCommandHandler(dbContext, hasher, queue);

            var response = await handler.HandleAsync(new RegisterUserCommand
            {
                Name = "Aarav",
                Email = "aarav@example.com",
                Password = "secret123",
                Role = UserRole.Buyer
            }, CancellationToken.None);

            Assert.Equal("aarav@example.com", response.Email);
            var savedUser = await dbContext.Users.SingleAsync();
            Assert.Equal("hashed-secret", savedUser.PasswordHash);

            await queue.Received(1).QueueAsync(
                Arg.Is<SendEmailBackgroundTask>(t => t != null),
                Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task HandleAsync_DuplicateEmail_ThrowsConflictException()
        {
            await using var dbContext = CreateDbContext();
            dbContext.Users.Add(new User
            {
                Name = "Existing",
                Email = "dup@example.com",
                PasswordHash = "hash",
                Role = UserRole.Buyer
            });
            await dbContext.SaveChangesAsync();

            var hasher = Substitute.For<IPasswordHasher>();
            var queue = Substitute.For<IBackgroundTaskQueue>();
            var handler = new RegisterUserCommandHandler(dbContext, hasher, queue);

            await Assert.ThrowsAsync<ConflictException>(() => handler.HandleAsync(new RegisterUserCommand
            {
                Name = "Another",
                Email = "dup@example.com",
                Password = "secret123",
                Role = UserRole.Buyer
            }, CancellationToken.None));
        }
    }
}
