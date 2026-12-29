using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using FhrsAggregator.Domain.Entities;
using FhrsAggregator.Domain.ValueObjects;

namespace FhrsAggregator.Application.Establishments;

public enum CsvRowStatus
{
    Valid,
    SkippedNonFhrs,
    SkippedInvalid
}

public readonly record struct CsvRowParseResult(CsvRowStatus Status, Establishment? Establishment = null);

public static class EstablishmentCsvParser
{
    public const string FhrsSchemeType = "FHRS";

    private static readonly string[] RequiredHeaders =
    [
        "FHRSID",
        "SchemeType",
        "BusinessName",
        "BusinessTypeID",
        "LocalAuthorityCode",
        "RatingValue",
        "RatingDate"
    ];

    public static async IAsyncEnumerable<CsvRowParseResult> ParseAsync(
        Stream csvStream,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(csvStream);

        using var reader = new StreamReader(
            csvStream,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 65536,
            leaveOpen: true);

        var csvReader = new StreamingCsvReader(reader);
        var headers = await csvReader.ReadRowAsync(cancellationToken);
        if (headers is null || headers.Count == 0)
        {
            throw new FormatException("CSV file is empty or missing a header row.");
        }

        var columns = BuildColumnMap(headers);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var fields = await csvReader.ReadRowAsync(cancellationToken);
            if (fields is null)
            {
                yield break;
            }

            if (fields.Count == 1 && string.IsNullOrWhiteSpace(fields[0]))
            {
                continue;
            }

            yield return ParseRow(fields, columns);
        }
    }

    private static ColumnMap BuildColumnMap(List<string> headers)
    {
        var indexByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < headers.Count; i++)
        {
            var name = headers[i].Trim();
            if (!string.IsNullOrEmpty(name))
            {
                indexByName.TryAdd(name, i);
            }
        }

        var missing = RequiredHeaders.Where(h => !indexByName.ContainsKey(h)).ToArray();
        if (missing.Length > 0)
        {
            throw new FormatException($"CSV is missing required header(s): {string.Join(", ", missing)}.");
        }

        int? Optional(string name) => indexByName.TryGetValue(name, out var idx) ? idx : null;

        var fhrsId = indexByName["FHRSID"];
        var schemeType = indexByName["SchemeType"];
        var businessName = indexByName["BusinessName"];
        var businessTypeId = indexByName["BusinessTypeID"];
        var localAuthorityCode = indexByName["LocalAuthorityCode"];
        var ratingValue = indexByName["RatingValue"];
        var ratingDate = indexByName["RatingDate"];
        var maxRequiredIndex = RequiredHeaders.Max(h => indexByName[h]);

        return new ColumnMap(
            FhrsId: fhrsId,
            SchemeType: schemeType,
            BusinessName: businessName,
            BusinessTypeId: businessTypeId,
            LocalAuthorityCode: localAuthorityCode,
            RatingValue: ratingValue,
            RatingDate: ratingDate,
            MaxRequiredIndex: maxRequiredIndex,
            AddressLine1: Optional("AddressLine1"),
            AddressLine2: Optional("AddressLine2"),
            AddressLine3: Optional("AddressLine3"),
            AddressLine4: Optional("AddressLine4"),
            Hygiene: Optional("Hygiene"),
            Structural: Optional("Structural"),
            ConfidenceInManagement: Optional("ConfidenceInManagement"));
    }

    private static CsvRowParseResult ParseRow(List<string> fields, ColumnMap cols)
    {
        if (fields.Count <= cols.MaxRequiredIndex)
        {
            return new CsvRowParseResult(CsvRowStatus.SkippedInvalid);
        }

        var schemeType = GetField(fields, cols.SchemeType);
        if (!string.Equals(schemeType, FhrsSchemeType, StringComparison.OrdinalIgnoreCase))
        {
            return new CsvRowParseResult(CsvRowStatus.SkippedNonFhrs);
        }

        var fhrsIdRaw = GetField(fields, cols.FhrsId);
        if (!int.TryParse(fhrsIdRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var fhrsId) || fhrsId <= 0)
        {
            return new CsvRowParseResult(CsvRowStatus.SkippedInvalid);
        }

        var businessTypeIdRaw = GetField(fields, cols.BusinessTypeId);
        _ = int.TryParse(businessTypeIdRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var businessTypeId);

        var ratingDateRaw = GetField(fields, cols.RatingDate);
        var ratingDate = string.IsNullOrEmpty(ratingDateRaw) ? null : ratingDateRaw;

        var hygiene = TryParseNullableInt(GetOptionalField(fields, cols.Hygiene));
        var structural = TryParseNullableInt(GetOptionalField(fields, cols.Structural));
        var confidence = TryParseNullableInt(GetOptionalField(fields, cols.ConfidenceInManagement));
        var scores = hygiene is not null || structural is not null || confidence is not null
            ? new InspectionScores(hygiene, structural, confidence)
            : null;

        var establishment = new Establishment
        {
            Id = fhrsId,
            BusinessTypeId = businessTypeId,
            Name = GetField(fields, cols.BusinessName),
            Address = Establishment.FormatAddress(
                GetOptionalField(fields, cols.AddressLine1),
                GetOptionalField(fields, cols.AddressLine2),
                GetOptionalField(fields, cols.AddressLine3),
                GetOptionalField(fields, cols.AddressLine4)),
            LocalAuthorityCode = GetField(fields, cols.LocalAuthorityCode),
            RatingDate = ratingDate,
            RatingValue = GetField(fields, cols.RatingValue),
            SchemeType = FhrsSchemeType,
            Scores = scores
        };

        return new CsvRowParseResult(CsvRowStatus.Valid, establishment);
    }

    private static string GetField(List<string> fields, int index) =>
        index < fields.Count ? fields[index].Trim() : string.Empty;

    private static string? GetOptionalField(List<string> fields, int? index) =>
        index is { } i && i < fields.Count ? fields[i].Trim() : null;

    private static int? TryParseNullableInt(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;

    private sealed record ColumnMap(
        int FhrsId,
        int SchemeType,
        int BusinessName,
        int BusinessTypeId,
        int LocalAuthorityCode,
        int RatingValue,
        int RatingDate,
        int MaxRequiredIndex,
        int? AddressLine1,
        int? AddressLine2,
        int? AddressLine3,
        int? AddressLine4,
        int? Hygiene,
        int? Structural,
        int? ConfidenceInManagement);

    private sealed class StreamingCsvReader(StreamReader reader)
    {
        private readonly char[] _buffer = new char[65536];
        private readonly StringBuilder _field = new(256);
        private int _pos;
        private int _len;

        public async ValueTask<List<string>?> ReadRowAsync(CancellationToken cancellationToken)
        {
            var fields = new List<string>(24);
            _field.Clear();
            var inQuotes = false;
            var fieldStarted = false;
            var anyCharInRow = false;

            while (true)
            {
                if (_pos >= _len)
                {
                    _len = await reader.ReadAsync(_buffer.AsMemory(), cancellationToken);
                    _pos = 0;
                    if (_len == 0)
                    {
                        if (inQuotes)
                        {
                            throw new FormatException("Malformed CSV: unclosed quoted field.");
                        }

                        if (!anyCharInRow)
                        {
                            return null;
                        }

                        fields.Add(_field.ToString());
                        return fields;
                    }
                }

                var ch = _buffer[_pos++];
                anyCharInRow = true;

                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        var next = await PeekCharAsync(cancellationToken);
                        if (next == '"')
                        {
                            _pos++;
                            _field.Append('"');
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        _field.Append(ch);
                    }
                }
                else
                {
                    if (ch == '"' && !fieldStarted)
                    {
                        inQuotes = true;
                        fieldStarted = true;
                    }
                    else if (ch == ',')
                    {
                        fields.Add(_field.ToString());
                        _field.Clear();
                        fieldStarted = false;
                    }
                    else if (ch == '\r')
                    {
                        var next = await PeekCharAsync(cancellationToken);
                        if (next == '\n')
                        {
                            _pos++;
                        }

                        fields.Add(_field.ToString());
                        return fields;
                    }
                    else if (ch == '\n')
                    {
                        fields.Add(_field.ToString());
                        return fields;
                    }
                    else
                    {
                        _field.Append(ch);
                        fieldStarted = true;
                    }
                }
            }
        }

        private async ValueTask<int> PeekCharAsync(CancellationToken cancellationToken)
        {
            if (_pos >= _len)
            {
                _len = await reader.ReadAsync(_buffer.AsMemory(), cancellationToken);
                _pos = 0;
                if (_len == 0)
                {
                    return -1;
                }
            }

            return _buffer[_pos];
        }
    }
}
