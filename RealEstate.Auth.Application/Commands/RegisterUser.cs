using Shared.Cqrs.Abstractions;
using Shared.Cqrs.Handlers;
using Microsoft.EntityFrameworkCore;
using RealEstate.Application.Common.Background;
using RealEstate.Application.Common.Exceptions;
using RealEstate.Application.Common.Interfaces;
using RealEstate.Domain.Entities;
using RealEstate.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RealEstate.Application.Auth.Commands
{

    public record RegisterUserCommand : ICommand<RegisterUserResponse>
    {
        public string Name { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string Password { get; init; } = string.Empty;
        public UserRole Role { get; init; }
    }

    public record RegisterUserResponse
    {
        public string Message { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public UserRole Role { get; init; }
    }

    public class RegisterUserCommandHandler(
        IApplicationDbContext dbContext,
        IPasswordHasher passwordHasher,
        IBackgroundTaskQueue backgroundTaskQueue)
        : ICommandHandler<RegisterUserCommand, RegisterUserResponse>
    {
        public async Task<RegisterUserResponse> HandleAsync(
            RegisterUserCommand request,
            CancellationToken ct)
        {
            var userExists = await dbContext.Users
                .AnyAsync(u => u.Email == request.Email, ct);

            if (userExists)
                throw new ConflictException("User already exists");

            // Hardcoded to 123456 temporarily for testing
            var verificationToken = "123456";

            var user = new User
            {
                Name = request.Name,
                Email = request.Email,
                PasswordHash = passwordHasher.Hash(request.Password),
                Role = request.Role,
                IsApproved = request.Role != UserRole.Seller,
                VerificationToken = verificationToken
            };

            await dbContext.Users.AddAsync(user);
            await dbContext.SaveChangesAsync(ct);

            await backgroundTaskQueue.QueueEmailAsync(
                user.Email,
                "Verify Your Email - Real Estate Platform",
                $"<p>Your email verification code is: <strong>{verificationToken}</strong></p>" +
                "<p>Please enter this code on the verification page to activate your account.</p>",
                ct);

            return new RegisterUserResponse
            {
                Message = "User registered. Please check your email for the verification code.",
                Email = user.Email,
                Name = user.Name,
                Role = user.Role
            };
        }
    }
}
