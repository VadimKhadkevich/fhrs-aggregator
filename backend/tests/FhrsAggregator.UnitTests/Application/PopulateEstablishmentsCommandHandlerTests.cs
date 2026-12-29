using System.Collections.Concurrent;
using System.Text;
using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Application.Establishments;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;
using NSubstitute;

namespace FhrsAggregator.UnitTests.Application;

public sealed class PopulateEstablishmentsCommandHandlerTests
{
    private const string Header =
        "FHRSID,SchemeType,BusinessName,BusinessTypeID,LocalAuthorityCode,RatingValue,RatingDate";

    [Fact]
    public async Task HandleAsync_BatchesInParallel_DeduplicatesWithinBatch_AndAggregatesCounts()
    {
        var csv = string.Join('\n',
            Header,
            "1,FHRS,One,1,027,5,2025-01-01",
            "1,FHRS,One Updated In Same Batch,1,027,4,2025-02-01",
            "2,FHRS,Two,1,027,3,2025-01-01",
            "3,FHIS,NonFhrs,1,760,Pass,2025-01-01",
            "bad,FHRS,InvalidId,1,027,5,2025-01-01",
            "4,FHRS,Four,1,027,Exempt,",
            "5,FHRS,Five,1,027,Pass and Eat Safe,2025-01-05");

        var captured = new ConcurrentBag<Establishment>();
        var batchCalls = 0;

        var repository = Substitute.For<IEstablishmentRepository>();
        repository.UpsertManyAsync(Arg.Any<IEnumerable<Establishment>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                Interlocked.Increment(ref batchCalls);
                var items = call.Arg<IEnumerable<Establishment>>().ToList();
                foreach (var item in items)
                {
                    captured.Add(item);
                }

                return Task.FromResult(new UpsertBatchResult(Inserted: items.Count, Updated: 0, Unchanged: 0));
            });

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var handler = new PopulateEstablishmentsCommandHandler(repository);

        var result = await handler.HandleAsync(
            new PopulateEstablishmentsCommand(stream, BatchSize: 2, MaxDegreeOfParallelism: 3));

        Assert.Equal(7, result.TotalRowsRead);
        Assert.Equal(4, result.Inserted);
        Assert.Equal(0, result.Updated);
        Assert.Equal(0, result.Unchanged);
        Assert.Equal(1, result.SkippedNonFhrs);
        Assert.Equal(1, result.SkippedInvalid);
        Assert.True(batchCalls >= 2);

        var entity1 = Assert.Single(captured, e => e.Id == 1);
        Assert.Equal("One Updated In Same Batch", entity1.Name);
        Assert.Equal("2025-02-01", entity1.RatingDate);
    }

    [Fact]
    public async Task HandleAsync_RepeatedIdAcrossBatches_ProcessesInOrderSoLaterRowWins()
    {
        var csv = string.Join('\n',
            Header,
            "10,FHRS,Older,1,027,3,2024-01-01",
            "14,FHRS,OtherSameShard,1,027,5,2024-01-01",
            "10,FHRS,Newer,1,027,5,2025-06-01");

        var writtenOrder = new List<string>();
        var repository = Substitute.For<IEstablishmentRepository>();
        repository.UpsertManyAsync(Arg.Any<IEnumerable<Establishment>>(), Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                var items = call.Arg<IEnumerable<Establishment>>().ToList();
                var target = items.FirstOrDefault(e => e.Id == 10);
                if (target?.Name == "Older")
                {
                    await Task.Delay(50);
                }

                if (target is not null)
                {
                    lock (writtenOrder)
                    {
                        writtenOrder.Add(target.Name);
                    }
                }

                return new UpsertBatchResult(Inserted: items.Count, Updated: 0, Unchanged: 0);
            });

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var handler = new PopulateEstablishmentsCommandHandler(repository);

        await handler.HandleAsync(new PopulateEstablishmentsCommand(stream, BatchSize: 2, MaxDegreeOfParallelism: 4));

        Assert.Equal(["Older", "Newer"], writtenOrder);
    }

    [Fact]
    public async Task HandleAsync_MissingHeaders_ThrowsFormatException()
    {
        var repository = Substitute.For<IEstablishmentRepository>();
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("WrongHeader\n1\n"));
        var handler = new PopulateEstablishmentsCommandHandler(repository);

        await Assert.ThrowsAsync<FormatException>(() =>
            handler.HandleAsync(new PopulateEstablishmentsCommand(stream)));

        await repository.DidNotReceive()
            .UpsertManyAsync(Arg.Any<IEnumerable<Establishment>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_RepositoryThrows_PropagatesExceptionWithoutDeadlock()
    {
        var csv = string.Join('\n',
            Header,
            "1,FHRS,One,1,027,5,2025-01-01",
            "2,FHRS,Two,1,027,5,2025-01-01",
            "3,FHRS,Three,1,027,5,2025-01-01");

        var repository = Substitute.For<IEstablishmentRepository>();
        repository.UpsertManyAsync(Arg.Any<IEnumerable<Establishment>>(), Arg.Any<CancellationToken>())
            .Returns<Task<UpsertBatchResult>>(_ => Task.FromException<UpsertBatchResult>(new InvalidOperationException("mongo down")));

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var handler = new PopulateEstablishmentsCommandHandler(repository);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.HandleAsync(new PopulateEstablishmentsCommand(stream, BatchSize: 1, MaxDegreeOfParallelism: 2)));

        Assert.Equal("mongo down", ex.Message);
    }
}
