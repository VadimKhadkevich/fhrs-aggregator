using System.Threading.Channels;
using FhrsAggregator.Application.Common.Cqrs;
using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;

namespace FhrsAggregator.Application.Establishments;

public sealed record PopulateEstablishmentsCommand(
    Stream CsvStream,
    int BatchSize = PopulateEstablishmentsCommand.DefaultBatchSize,
    int MaxDegreeOfParallelism = PopulateEstablishmentsCommand.DefaultMaxDegreeOfParallelism)
    : ICommand<PopulateEstablishmentsResult>
{
    public const int DefaultBatchSize = 1000;
    public const int DefaultMaxDegreeOfParallelism = 4;
}

public sealed class PopulateEstablishmentsCommandHandler(IEstablishmentRepository repository)
    : ICommandHandler<PopulateEstablishmentsCommand, PopulateEstablishmentsResult>
{
    public async Task<PopulateEstablishmentsResult> HandleAsync(
        PopulateEstablishmentsCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command.CsvStream);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(command.BatchSize, 0);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(command.MaxDegreeOfParallelism, 0);

        var parallelism = command.MaxDegreeOfParallelism;
        var batchSize = command.BatchSize;

        var channel = Channel.CreateBounded<IReadOnlyList<Establishment>>(
            new BoundedChannelOptions(parallelism * 2)
            {
                SingleWriter = true,
                SingleReader = false,
                FullMode = BoundedChannelFullMode.Wait
            });

        var totalRowsRead = 0;
        var skippedNonFhrs = 0;
        var skippedInvalid = 0;
        var inserted = 0;
        var updated = 0;
        var unchanged = 0;

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var ct = linkedCts.Token;

        var consumers = Enumerable.Range(0, parallelism)
            .Select(_ => Task.Run(async () =>
            {
                try
                {
                    await foreach (var batch in channel.Reader.ReadAllAsync(ct))
                    {
                        var result = await repository.UpsertManyAsync(batch, ct);
                        Interlocked.Add(ref inserted, result.Inserted);
                        Interlocked.Add(ref updated, result.Updated);
                        Interlocked.Add(ref unchanged, result.Unchanged);
                    }
                }
                catch
                {
                    await linkedCts.CancelAsync();
                    throw;
                }
            }, ct))
            .ToArray();

        Exception? producerException = null;
        try
        {
            var currentBatch = new Dictionary<int, Establishment>(batchSize);

            await foreach (var row in EstablishmentCsvParser.ParseAsync(command.CsvStream, ct))
            {
                totalRowsRead++;

                switch (row.Status)
                {
                    case CsvRowStatus.SkippedNonFhrs:
                        skippedNonFhrs++;
                        break;
                    case CsvRowStatus.SkippedInvalid:
                        skippedInvalid++;
                        break;
                    case CsvRowStatus.Valid when row.Establishment is not null:
                        currentBatch[row.Establishment.Id] = row.Establishment;
                        if (currentBatch.Count >= batchSize)
                        {
                            await channel.Writer.WriteAsync(currentBatch.Values.ToArray(), ct);
                            currentBatch.Clear();
                        }
                        break;
                }
            }

            if (currentBatch.Count > 0)
            {
                await channel.Writer.WriteAsync(currentBatch.Values.ToArray(), ct);
            }
        }
        catch (Exception ex)
        {
            producerException = ex;
            await linkedCts.CancelAsync();
        }
        finally
        {
            channel.Writer.TryComplete(producerException);
        }

        try
        {
            await Task.WhenAll(consumers);
        }
        catch when (producerException is not null and not OperationCanceledException)
        {
            throw producerException;
        }

        if (producerException is not null)
        {
            throw producerException;
        }

        return new PopulateEstablishmentsResult(
            TotalRowsRead: totalRowsRead,
            Inserted: inserted,
            Updated: updated,
            Unchanged: unchanged,
            SkippedNonFhrs: skippedNonFhrs,
            SkippedInvalid: skippedInvalid);
    }
}
