using System.Net.Http.Headers;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Infrastructure.ExternalApis;
using FhrsAggregator.Infrastructure.Persistence;
using FhrsAggregator.Infrastructure.Persistence.Repositories;
using FhrsAggregator.Infrastructure.Reporting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace FhrsAggregator.Infrastructure;

public static class DependencyInjection
{
    public const string MongoConnectionStringEnvVar = "MONGODB_CONNECTION_STRING";

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<MongoDbOptions>(configuration.GetSection(MongoDbOptions.SectionName));
        services.PostConfigure<MongoDbOptions>(options =>
        {
            var envConnectionString = configuration[MongoConnectionStringEnvVar];
            if (!string.IsNullOrWhiteSpace(envConnectionString))
            {
                options.ConnectionString = envConnectionString;
            }
        });

        services.AddSingleton<IMongoClient>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<MongoDbOptions>>().Value;
            var connectionString = string.IsNullOrWhiteSpace(options.ConnectionString)
                ? "mongodb://localhost:27017"
                : options.ConnectionString;

            return new MongoClient(connectionString);
        });

        services.AddSingleton<MongoDbContext>();
        services.AddScoped<IEstablishmentRepository, MongoEstablishmentRepository>();
        services.AddScoped<ILocalAuthorityRepository, MongoLocalAuthorityRepository>();
        services.AddScoped<IRegionRepository, MongoRegionRepository>();
        services.AddScoped<ICountryRepository, MongoCountryRepository>();
        services.AddScoped<IBusinessTypeRepository, MongoBusinessTypeRepository>();
        services.AddScoped<IScoreDescriptorRepository, MongoScoreDescriptorRepository>();
        services.AddScoped<IReportGenerator, ReportGenerator>();

        services.Configure<FhrsApiOptions>(configuration.GetSection(FhrsApiOptions.SectionName));
        services.AddHttpClient<IFhrsApiClient, FhrsApiClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<FhrsApiOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            client.DefaultRequestHeaders.Add("x-api-version", options.ApiVersion);
        });

        return services;
    }
}
