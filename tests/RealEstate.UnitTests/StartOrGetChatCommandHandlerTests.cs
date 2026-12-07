using Microsoft.EntityFrameworkCore;
using NSubstitute;
using RealEstate.Application.Chats.Commands;
using RealEstate.Application.Common.Exceptions;
using RealEstate.Application.Common.Interfaces;
using RealEstate.Domain.Entities;
using RealEstate.Domain.Enums;
using RealEstate.Infrastructure.Persistence;
using RealEstate.Infrastructure.Persistence.Interceptors;
using Xunit;

namespace RealEstate.UnitTests
{
    public class StartOrGetChatCommandHandlerTests
    {
        private static ApplicationDbContext CreateDbContext(ICurrentUserService currentUserService)
        {
            var interceptor = new AuditableEntityInterceptor(currentUserService);
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .AddInterceptors(interceptor)
                .Options;
            return new ApplicationDbContext(options);
        }

        [Fact]
        public async Task HandleAsync_SoftDeletedCaller_IsFilteredOutByGlobalQueryFilter()
        {
            var currentUser = Substitute.For<ICurrentUserService>();
            await using var dbContext = CreateDbContext(currentUser);

            var deletedUser = new User { Name = "Deleted", Email = "del@example.com", PasswordHash = "h", Role = UserRole.Buyer, IsDeleted = true };
            var seller = new User { Name = "Seller", Email = "seller@example.com", PasswordHash = "h", Role = UserRole.Seller };
            dbContext.Users.AddRange(deletedUser, seller);
            await dbContext.SaveChangesAsync();

            currentUser.UserId.Returns(deletedUser.Id);
            var handler = new StartOrGetChatCommandHandler(dbContext, currentUser);

            await Assert.ThrowsAsync<NotFoundException>(() =>
                handler.HandleAsync(new StartOrGetChatCommand { SellerId = seller.Id }, CancellationToken.None));
        }

        [Fact]
        public async Task HandleAsync_ValidBuyerAndSeller_SetsAuditActorAndCreatesChat()
        {
            var currentUser = Substitute.For<ICurrentUserService>();
            await using var dbContext = CreateDbContext(currentUser);

            var buyer = new User { Name = "Buyer", Email = "buyer@example.com", PasswordHash = "h", Role = UserRole.Buyer };
            var seller = new User { Name = "Seller", Email = "seller@example.com", PasswordHash = "h", Role = UserRole.Seller };
            dbContext.Users.AddRange(buyer, seller);
            await dbContext.SaveChangesAsync();

            currentUser.UserId.Returns(buyer.Id);
            var handler = new StartOrGetChatCommandHandler(dbContext, currentUser);
            var chatDto = await handler.HandleAsync(new StartOrGetChatCommand { SellerId = seller.Id }, CancellationToken.None);

            var savedChat = await dbContext.Chats.SingleAsync(c => c.Id == chatDto.Id);
            Assert.Equal(buyer.Id, savedChat.CreatedBy);
            Assert.Equal(buyer.Id, savedChat.ModifiedBy);
        }
    }
}
