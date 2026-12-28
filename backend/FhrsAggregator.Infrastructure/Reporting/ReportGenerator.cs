using FhrsAggregator.Application.Common.Models;
using FhrsAggregator.Application.Interfaces;
using FhrsAggregator.Domain.Entities;
using FhrsAggregator.Domain.Enums;

namespace FhrsAggregator.Infrastructure.Reporting;

public sealed class ReportGenerator : IReportGenerator
{
    public Task<ReportResult> GenerateAsync(
        IReadOnlyList<Establishment> establishments,
        ReportFormat format,
        CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("Report generation will be implemented in a dedicated feature PR.");
}
