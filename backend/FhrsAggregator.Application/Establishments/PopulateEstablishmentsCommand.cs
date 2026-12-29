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

        // Partition by FHRSID so repeated IDs across batches always hit the same worker in FIFO order.
        var channels = Enumerable.Range(0, parallelism)
            .Select(_ => Channel.CreateBounded<IReadOnlyList<Establishment>>(
                new BoundedChannelOptions(2)
                {
                    SingleWriter = true,
                    SingleReader = true,
                    FullMode = BoundedChannelFullMode.Wait
                }))
            .ToArray();

        var totalRowsRead = 0;
        var skippedNonFhrs = 0;
        var skippedInvalid = 0;
        var inserted = 0;
        var updated = 0;
        var unchanged = 0;

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var ct = linkedCts.Token;

        var consumers = channels
            .Select(ch => Task.Run(async () =>
            {
                try
                {
                    await foreach (var batch in ch.Reader.ReadAllAsync(ct))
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
            var shardBatches = Enumerable.Range(0, parallelism)
                .Select(_ => new Dictionary<int, Establishment>(batchSize))
                .ToArray();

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
                        var shard = (int)((uint)row.Establishment.Id % (uint)parallelism);
                        var batch = shardBatches[shard];
                        batch[row.Establishment.Id] = row.Establishment;
                        if (batch.Count >= batchSize)
                        {
                            await channels[shard].Writer.WriteAsync(batch.Values.ToArray(), ct);
                            batch.Clear();
                        }
                        break;
                }
            }

            for (var shard = 0; shard < parallelism; shard++)
            {
                if (shardBatches[shard].Count > 0)
                {
                    await channels[shard].Writer.WriteAsync(shardBatches[shard].Values.ToArray(), ct);
                }
            }
        }
        catch (Exception ex)
        {
            producerException = ex;
            await linkedCts.CancelAsync();
        }
        finally
        {
            foreach (var ch in channels)
            {
                ch.Writer.TryComplete(producerException);
            }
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
