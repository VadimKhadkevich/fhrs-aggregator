using System.ComponentModel.DataAnnotations;
using System.Reflection;
using FhrsAggregator.Api.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FhrsAggregator.UnitTests.Api;

public sealed class IntRangeValidationFilterTests
{
    private static readonly EndpointFilterDelegate Next = _ => ValueTask.FromResult<object?>("next");

    private static void Annotated(string text, [Range(1, 200)] int size, [Range(1, 10)] int? id) { }
    private static void NotAnnotated(int size) { }

    private static EndpointFilterDelegate CreateFilter(string method) =>
        IntRangeValidationFilter.Create(
            new EndpointFilterFactoryContext
            {
                MethodInfo = typeof(IntRangeValidationFilterTests)
                    .GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static)!,
                ApplicationServices = null!
            },
            Next);

    private static ValueTask<object?> Invoke(int size, int? id) =>
        CreateFilter(nameof(Annotated))(
            new DefaultEndpointFilterInvocationContext(new DefaultHttpContext(), "text", size, id));

    [Theory]
    [InlineData(1, null)]
    [InlineData(200, 1)]
    [InlineData(20, 10)]
    public async Task ValidValues_CallNext(int size, int? id) =>
        Assert.Equal("next", await Invoke(size, id));

    [Theory]
    [InlineData(0, null, new[] { "size" })]
    [InlineData(201, 1, new[] { "size" })]
    [InlineData(20, 11, new[] { "id" })]
    [InlineData(-1, 0, new[] { "size", "id" })]
    public async Task InvalidValues_ReturnEveryInvalidField(int size, int? id, string[] invalidFields)
    {
        var problem = Assert.IsType<ValidationProblem>(await Invoke(size, id));

        Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);
        Assert.Equal(invalidFields, problem.ProblemDetails.Errors.Keys);
    }

    [Fact]
    public void EndpointWithoutRules_IsNotWrapped() =>
        Assert.Same(Next, CreateFilter(nameof(NotAnnotated)));
}
