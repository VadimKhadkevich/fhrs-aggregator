namespace FhrsAggregator.Application.Common.Models;

public sealed record ReportResult(
    byte[] Content,
    string ContentType,
    string FileName);
