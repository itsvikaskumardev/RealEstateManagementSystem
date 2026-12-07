var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.RealEstate_API>("realestate-api")
    .WithHttpHealthCheck("/health");

builder.Build().Run();
