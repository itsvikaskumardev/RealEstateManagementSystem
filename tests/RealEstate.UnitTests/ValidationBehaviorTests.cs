using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using RealEstate.Application.Common.Behaviors;
using RealEstate.Application.Property.Commands;
using RealEstate.Application.Property.Validator;
using RealEstate.Domain.Enums;
using Shared.Cqrs.Abstractions;
using Shared.Cqrs.Dispatching;
using Shared.Cqrs.Handlers;
using Xunit;

namespace RealEstate.UnitTests
{
    public class ValidationBehaviorTests
    {
        [Fact]
        public async Task Dispatcher_WithInvalidAddPropertyCommand_ThrowsValidationExceptionAndSkipsHandler()
        {
            var handler = Substitute.For<ICommandHandler<AddPropertyCommand, AddPropertyResponse>>();

            var services = new ServiceCollection();
            services.AddScoped<IDispatcher, Dispatcher>();
            services.AddSingleton(handler);
            services.AddSingleton<IValidator<AddPropertyCommand>, AddPropertyCommandValidator>();
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

            using var provider = services.BuildServiceProvider();
            var dispatcher = provider.GetRequiredService<IDispatcher>();

            var invalidCommand = new AddPropertyCommand
            {
                Title = "",
                Description = "",
                Price = 0,
                City = "",
                Area = "",
                Pincode = "",
                PropertyType = PropertyType.Apartment
            };

            var ex = await Assert.ThrowsAsync<ValidationException>(
                () => dispatcher.SendAsync<AddPropertyCommand, AddPropertyResponse>(invalidCommand));

            Assert.Contains(ex.Errors, e => e.PropertyName == nameof(AddPropertyCommand.Title));
            Assert.Contains(ex.Errors, e => e.PropertyName == nameof(AddPropertyCommand.Price));
            await handler.DidNotReceiveWithAnyArgs().HandleAsync(default!, default);
        }

        [Fact]
        public async Task Dispatcher_WithValidAddPropertyCommand_InvokesHandler()
        {
            var expected = new AddPropertyResponse { Success = true };
            var handler = Substitute.For<ICommandHandler<AddPropertyCommand, AddPropertyResponse>>();
            handler.HandleAsync(Arg.Any<AddPropertyCommand>(), Arg.Any<CancellationToken>())
                .Returns(expected);

            var services = new ServiceCollection();
            services.AddScoped<IDispatcher, Dispatcher>();
            services.AddSingleton(handler);
            services.AddSingleton<IValidator<AddPropertyCommand>, AddPropertyCommandValidator>();
            services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

            using var provider = services.BuildServiceProvider();
            var dispatcher = provider.GetRequiredService<IDispatcher>();

            var validCommand = new AddPropertyCommand
            {
                Title = "2 BHK Flat",
                Description = "Spacious apartment",
                Price = 5500000,
                City = "Bengaluru",
                Area = "Indiranagar",
                Pincode = "560038",
                PropertyType = PropertyType.Apartment,
                Status = PropertyStatus.Sale
            };

            var result = await dispatcher.SendAsync<AddPropertyCommand, AddPropertyResponse>(validCommand);

            Assert.True(result.Success);
            await handler.Received(1).HandleAsync(validCommand, Arg.Any<CancellationToken>());
        }
    }
}
