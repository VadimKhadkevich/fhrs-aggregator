using FhrsAggregator.Api.Endpoints;
using FhrsAggregator.Api.Security;
using FhrsAggregator.Api.Validation;
using FhrsAggregator.Application;
using FhrsAggregator.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services.Configure<PopulateEndpointOptions>(
    builder.Configuration.GetSection(PopulateEndpointOptions.SectionName));

builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options => options.AddPopulateEndpoint());

var app = builder.Build();

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/api/hello", () => Results.Ok(new
{
    message = "Hello from the .NET 10 API!"
}));

var api = app.MapGroup("/api").WithIntRangeValidation();
api.MapReferenceDataEndpoints();
api.MapEstablishmentEndpoints();

app.Run();

public partial class Program;
