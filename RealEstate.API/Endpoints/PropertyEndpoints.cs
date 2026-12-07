using Microsoft.AspNetCore.Mvc;
using RealEstate.API.Dto;
using RealEstate.API.Extensions;
using RealEstate.Application.Analytics.Queries;
using RealEstate.Application.Common.Models;
using RealEstate.Application.Property.Commands;
using RealEstate.Application.Property.Dto;
using RealEstate.Application.Property.Queries;
using RealEstate.Domain.Enums;
using Shared.Cqrs.Abstractions;
using System.Text.Json;

namespace RealEstate.API.Endpoints
{
    public static class PropertyEndpoints
    {
        public static void MapPropertyEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapApiV1Group("/api/property", "Property");

            group.MapGet("/counts", async ([FromServices] IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var counts = await dispatcher.QueryAsync<GetPropertyCountsQuery, Dictionary<string, int>>(new GetPropertyCountsQuery(), ct);
                return context.OkResponse(counts);
            }).WithName("GetPropertyCounts");

            group.MapPost("/", async ([FromForm] AddPropertyRequest request, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var images = request.Images?
                    .Select(f => new PropertyImageUpload(f.OpenReadStream(), f.FileName))
                    .ToList() ?? new List<PropertyImageUpload>();

                var command = new AddPropertyCommand
                {
                    Title = request.Title,
                    Description = request.Description,
                    Price = request.Price,
                    City = request.City,
                    Area = request.Area,
                    Pincode = request.Pincode,
                    PropertyType = request.PropertyType,
                    Bhk = request.Bhk,
                    Bathrooms = request.Bathrooms,
                    AreaSize = request.AreaSize,
                    Furnishing = request.Furnishing,
                    Status = request.Status,
                    Amenities = ParseAmenities(request.Amenities ?? ""),
                    Latitude = request.Latitude,
                    Longitude = request.Longitude,
                    Images = images
                };

                var result = await dispatcher.SendAsync<AddPropertyCommand, AddPropertyResponse>(command, ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .DisableAntiforgery()
            .WithName("AddProperty");

            group.MapGet("/my", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetMyPropertiesQuery, List<PropertyDto>>(new GetMyPropertiesQuery(), ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .WithName("GetMyProperties");

            group.MapPut("/{id:Guid}", async (Guid id, [FromForm] UpdatePropertyRequest request, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var newImages = request.Images?
                    .Select(f => new PropertyImageUpload(f.OpenReadStream(), f.FileName))
                    .ToList();

                List<string>? existingImageUrls = null;
                if (!string.IsNullOrEmpty(request.ExistingImages))
                {
                    existingImageUrls = ParseExistingImages(request.ExistingImages);
                }

                var command = new UpdatePropertyCommand
                {
                    PropertyId = id,
                    Title = request.Title,
                    Description = request.Description,
                    Price = request.Price,
                    City = request.City,
                    Area = request.Area,
                    Pincode = request.Pincode,
                    PropertyType = request.PropertyType,
                    Bhk = request.Bhk,
                    Bathrooms = request.Bathrooms,
                    AreaSize = request.AreaSize,
                    Furnishing = request.Furnishing,
                    Status = request.Status,
                    Amenities = !string.IsNullOrEmpty(request.Amenities) ? ParseAmenities(request.Amenities) : null,
                    Latitude = request.Latitude,
                    Longitude = request.Longitude,
                    ExistingImageUrls = existingImageUrls,
                    NewImages = newImages ?? []
                };

                var result = await dispatcher.SendAsync<UpdatePropertyCommand, UpdatePropertyResponse>(command, ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .DisableAntiforgery()
            .WithName("UpdateProperty");

            group.MapDelete("/{id:Guid}", async (Guid id, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<DeletePropertyBySellerCommand, DeletePropertyBySellerResponse>(new DeletePropertyBySellerCommand { PropertyId = id }, ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .WithName("DeletePropertyBySeller");

            group.MapPatch("/{id:Guid}/status", async (Guid id, UpdatePropertyStatusRequestBody body, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.SendAsync<UpdatePropertyStatusCommand, UpdatePropertyStatusResponse>(new UpdatePropertyStatusCommand
                {
                    PropertyId = id,
                    Status = body.Status
                }, ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .WithName("UpdatePropertyStatus");

            group.MapGet("/", async ([AsParameters] GetAllPropertiesQuery query, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetAllPropertiesQuery, PaginatedList<PropertyDto>>(query, ct);
                return context.OkResponse(result);
            })
            .WithName("GetProperties");

            group.MapGet("/{id:Guid}", async (Guid id, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetPropertyDetailsQuery, GetPropertyDetailsResponse>(new GetPropertyDetailsQuery { PropertyId = id }, ct);
                return context.OkResponse(result);
            })
            .WithName("GetPropertyDetails");

            group.MapGet("/seller/dashboard", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetSellerDashboardQuery, SellerDashboardStatsDto>(new GetSellerDashboardQuery(), ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization()
            .WithName("GetSellerDashboard");

            group.MapGet("/seller/analytics", async (IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetSellerAnalyticsQuery, SellerAnalyticsDto>(new GetSellerAnalyticsQuery(), ct);
                return context.OkResponse(result);
            })
            .RequireAuthorization(policy => policy.RequireRole("seller", "Seller"))
            .WithName("GetSellerAnalytics");

            group.MapPost("/{id:Guid}/reviews", async (Guid id, [FromBody] CreateReviewRequestBody body, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var command = new CreateReviewCommand(id, body.Rating, body.Comment);
                var result = await dispatcher.SendAsync<CreateReviewCommand, Guid>(command, ct);
                return context.OkResponse(new { reviewId = result });
            })
            .RequireAuthorization()
            .WithName("CreatePropertyReview");

            group.MapPut("/reviews/{reviewId:Guid}", async (Guid reviewId, [FromBody] UpdateReviewRequestBody body, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var command = new UpdateReviewCommand(reviewId, body.Rating, body.Comment);
                await dispatcher.SendAsync(command, ct);
                return context.OkResponse<object?>(null);
            })
            .RequireAuthorization()
            .WithName("UpdatePropertyReview");

            group.MapDelete("/reviews/{reviewId:Guid}", async (Guid reviewId, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                await dispatcher.SendAsync(new DeleteReviewCommand(reviewId), ct);
                return context.OkResponse<object?>(null);
            })
            .RequireAuthorization()
            .WithName("DeletePropertyReview");

            group.MapGet("/{id:Guid}/reviews", async (Guid id, IDispatcher dispatcher, HttpContext context, CancellationToken ct) =>
            {
                var result = await dispatcher.QueryAsync<GetPropertyReviewsQuery, List<ReviewDto>>(new GetPropertyReviewsQuery(id), ct);
                return context.OkResponse(result);
            })
            .WithName("GetPropertyReviews");
        }

        private static List<string> ParseAmenities(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return [];

            try
            {
                var parsed = JsonSerializer.Deserialize<List<string>>(raw);
                if (parsed is not null)
                    return parsed;
            }
            catch (JsonException)
            {
                // fall through to comma-split
            }

            return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
        }

        private static List<string> ParseExistingImages(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return [];
            try
            {
                return JsonSerializer.Deserialize<List<string>>(raw) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }
    }

    public record UpdatePropertyStatusRequestBody(PropertyStatus Status);
    public record CreateReviewRequestBody(int Rating, string Comment);
    public record UpdateReviewRequestBody(int Rating, string Comment);
}
