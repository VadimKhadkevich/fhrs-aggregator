using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Domain.Entities;
using FhrsAggregator.Domain.Enums;

namespace FhrsAggregator.Application.Interfaces;

public interface IReportGenerator
{
    Task<ReportResult> GenerateAsync(
        IReadOnlyList<Establishment> establishments,
        ReportFormat format,
        CancellationToken cancellationToken = default);
}
