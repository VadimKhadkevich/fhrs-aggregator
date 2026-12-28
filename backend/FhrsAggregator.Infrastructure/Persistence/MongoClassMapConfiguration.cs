using FhrsAggregator.Domain.Entities;
using FhrsAggregator.Domain.ValueObjects;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;

namespace FhrsAggregator.Infrastructure.Persistence;

public static class MongoClassMapConfiguration
{
    private static readonly Lock SyncRoot = new();
    private static bool _registered;

    public static void Register()
    {
        if (_registered)
        {
            return;
        }

        lock (SyncRoot)
        {
            if (_registered)
            {
                return;
            }

            string?[] mappedNamespaces = [typeof(Establishment).Namespace, typeof(InspectionScores).Namespace];
            var conventionPack = new ConventionPack
            {
                new CamelCaseElementNameConvention(),
                new IgnoreExtraElementsConvention(true)
            };

            ConventionRegistry.Register(
                "FhrsDomainConventions",
                conventionPack,
                type => mappedNamespaces.Contains(type.Namespace));

            RegisterEntityMap<Country>(cm => cm.MapIdProperty(x => x.Id));
            RegisterEntityMap<Region>(cm => cm.MapIdProperty(x => x.Id));
            RegisterEntityMap<Authority>(cm => cm.MapIdProperty(x => x.Id));
            RegisterEntityMap<ScoreDescriptor>(cm => cm.MapIdProperty(x => x.Id));
            RegisterEntityMap<BusinessType>(cm => cm.MapIdProperty(x => x.Id));
            RegisterEntityMap<Establishment>(cm => cm.MapIdProperty(x => x.Id));

            _registered = true;
        }
    }

    private static void RegisterEntityMap<TEntity>(Action<BsonClassMap<TEntity>> configure)
    {
        if (BsonClassMap.IsClassMapRegistered(typeof(TEntity)))
        {
            return;
        }

        BsonClassMap.RegisterClassMap<TEntity>(cm =>
        {
            cm.AutoMap();
            configure(cm);
        });
    }
}
