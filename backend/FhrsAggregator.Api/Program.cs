using FhrsAggregator.Application;
using FhrsAggregator.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.MapGet("/api/hello", () => Results.Ok(new
{
    message = "Hello from the .NET 10 API!"
}));

app.Run();

public partial class Program;
