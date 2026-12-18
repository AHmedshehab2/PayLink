using System.Globalization;
using PayLink.Application.Common.Exceptions;
using PayLink.Application.Reconciliation;

namespace PayLink.Infrastructure.Reconciliation;

/// <summary>Parses the agreed settlement CSV format with transaction reference, status, and bill amount columns.</summary>
public sealed class SettlementCsvParser
{
    public const int MaximumRows = 100_000;
    public const int MaximumFileCharacters = 10_000_000;

    public async Task<IReadOnlyList<SettlementEntry>> ParseAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var reader = new StreamReader(stream, leaveOpen: true);
        var headerLine = await reader.ReadLineAsync(cancellationToken);
        if (headerLine is null)
            throw new ApplicationValidationException("Settlement CSV is empty.");

        var headers = ParseLine(headerLine)
            .Select(value => value.Trim().TrimStart('\uFEFF').ToLowerInvariant())
            .ToArray();
        var referenceIndex = FindHeader(headers, "biller_transaction_reference", "biller_tx_ref", "reference");
        var statusIndex = FindHeader(headers, "status", "biller_status");
        var amountIndex = FindHeader(headers, "bill_amount", "amount");
        if (referenceIndex < 0 || statusIndex < 0 || amountIndex < 0)
            throw new ApplicationValidationException(
                "Settlement CSV must contain reference, status, and bill_amount columns.");

        var entries = new List<SettlementEntry>();
        var charactersRead = headerLine.Length;
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            charactersRead += line.Length + Environment.NewLine.Length;
            if (charactersRead > MaximumFileCharacters)
                throw new ApplicationValidationException("Settlement CSV cannot exceed 10 MB.");
            if (string.IsNullOrWhiteSpace(line))
                continue;
            if (entries.Count >= MaximumRows)
                throw new ApplicationValidationException($"Settlement CSV cannot exceed {MaximumRows} rows.");

            var values = ParseLine(line);
            var requiredIndex = Math.Max(referenceIndex, Math.Max(statusIndex, amountIndex));
            if (values.Count <= requiredIndex)
                throw new ApplicationValidationException($"Settlement CSV row {entries.Count + 2} has missing columns.");
            if (!decimal.TryParse(values[amountIndex], NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
                throw new ApplicationValidationException($"Settlement CSV row {entries.Count + 2} has an invalid bill amount.");

            entries.Add(new SettlementEntry(
                values[referenceIndex], values[statusIndex], amount));
        }

        return entries;
    }

    private static int FindHeader(string[] headers, params string[] acceptedNames)
    {
        for (var index = 0; index < headers.Length; index++)
            if (acceptedNames.Contains(headers[index], StringComparer.OrdinalIgnoreCase))
                return index;
        return -1;
    }

    private static IReadOnlyList<string> ParseLine(string line)
    {
        var fields = new List<string>();
        var field = new System.Text.StringBuilder();
        var quoted = false;

        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (character == '"')
            {
                if (quoted && index + 1 < line.Length && line[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                }
                else
                {
                    quoted = !quoted;
                }
            }
            else if (character == ',' && !quoted)
            {
                fields.Add(field.ToString().Trim());
                field.Clear();
            }
            else
            {
                field.Append(character);
            }
        }

        if (quoted)
            throw new ApplicationValidationException("Settlement CSV contains an unclosed quoted field.");

        fields.Add(field.ToString().Trim());
        return fields;
    }
}
