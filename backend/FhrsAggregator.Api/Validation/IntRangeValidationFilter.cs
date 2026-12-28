using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace FhrsAggregator.Api.Validation;

/// <summary>
/// Validates int parameters annotated with <see cref="RangeAttribute"/> and returns a 400
/// listing every invalid field. The same attribute provides the limits shown in Swagger.
/// </summary>
public static class IntRangeValidationFilter
{
    private sealed record Rule(int Index, string Name, RangeAttribute Range);

    public static TBuilder WithIntRangeValidation<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilterFactory(Create);

    public static EndpointFilterDelegate Create(
        EndpointFilterFactoryContext factoryContext,
        EndpointFilterDelegate next)
    {
        var rules = factoryContext.MethodInfo.GetParameters()
            .Where(p => (Nullable.GetUnderlyingType(p.ParameterType) ?? p.ParameterType) == typeof(int))
            .Select(p => (Parameter: p, Range: p.GetCustomAttribute<RangeAttribute>()))
            .Where(x => x.Range is not null)
            .Select(x => new Rule(x.Parameter.Position, x.Parameter.Name!, x.Range!))
            .ToArray();

        if (rules.Length == 0)
        {
            return next;
        }

        return context =>
        {
            var errors = rules
                .Where(r => !r.Range.IsValid(context.Arguments[r.Index]))
                .ToDictionary(r => r.Name, r => new[] { r.Range.FormatErrorMessage(r.Name) });

            return errors.Count == 0
                ? next(context)
                : ValueTask.FromResult<object?>(TypedResults.ValidationProblem(errors));
        };
    }
}
