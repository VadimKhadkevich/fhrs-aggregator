using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Common.Models;
using NSubstitute;

namespace FhrsAggregator.UnitTests.Application;

public sealed class DispatcherTests
{
    public sealed record SampleQuery(int Id) : IQuery<string>;
    public sealed record SampleCommand(string Value) : ICommand<int>;

    [Fact]
    public async Task QueryAsync_DispatchesToRegisteredHandler()
    {
        var handler = Substitute.For<IQueryHandler<SampleQuery, string>>();
        handler.HandleAsync(Arg.Is<SampleQuery>(q => q.Id == 42), Arg.Any<CancellationToken>())
            .Returns("ok-42");

        var serviceProvider = Substitute.For<IServiceProvider>();
        serviceProvider.GetService(typeof(IQueryHandler<SampleQuery, string>)).Returns(handler);

        var dispatcher = new Dispatcher(serviceProvider);

        var result = await dispatcher.QueryAsync(new SampleQuery(42));

        Assert.Equal("ok-42", result);
    }

    [Fact]
    public async Task SendAsync_DispatchesToRegisteredHandler()
    {
        var handler = Substitute.For<ICommandHandler<SampleCommand, int>>();
        handler.HandleAsync(Arg.Is<SampleCommand>(c => c.Value == "sync"), Arg.Any<CancellationToken>())
            .Returns(10);

        var serviceProvider = Substitute.For<IServiceProvider>();
        serviceProvider.GetService(typeof(ICommandHandler<SampleCommand, int>)).Returns(handler);

        var dispatcher = new Dispatcher(serviceProvider);

        var result = await dispatcher.SendAsync(new SampleCommand("sync"));

        Assert.Equal(10, result);
    }

    [Theory]
    [InlineData(0, 20, 0)]
    [InlineData(1, 20, 1)]
    [InlineData(20, 20, 1)]
    [InlineData(21, 20, 2)]
    public void PagedResult_TotalPages_CalculatedCorrectly(int totalCount, int pageSize, int expectedPages)
    {
        var page = new PagedResult<string>([], totalCount, 1, pageSize);

        Assert.Equal(expectedPages, page.TotalPages);
    }
}
