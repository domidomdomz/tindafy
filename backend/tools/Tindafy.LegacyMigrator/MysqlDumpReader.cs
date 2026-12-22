using System.Globalization;
using System.Text;

namespace Tindafy.LegacyMigrator;

/// <summary>
/// Streaming parser for MySqlBackup.NET .sql dump files.
/// Parses INSERT INTO `table`(...) VALUES blocks and yields one string?[] per row.
/// </summary>
public static class MysqlDumpReader
{
    public static IEnumerable<(string Table, string?[] Values)> ReadRows(
        string sqlFilePath,
        IReadOnlySet<string> targetTables)
    {
        using var reader = new StreamReader(sqlFilePath, Encoding.Latin1, detectEncodingFromByteOrderMarks: true, bufferSize: 1 << 16);
        string? currentTable = null;
        string? line;

        while ((line = reader.ReadLine()) is not null)
        {
            if (line.StartsWith("INSERT INTO `", StringComparison.Ordinal))
            {
                var endTick = line.IndexOf('`', 13);
                if (endTick > 13)
                {
                    var table = line.Substring(13, endTick - 13);
                    currentTable = targetTables.Contains(table) ? table : null;
                }
                else
                {
                    currentTable = null;
                }
                continue;
            }

            if (currentTable is null)
                continue;

            if (line.Length == 0 || line[0] != '(')
            {
                currentTable = null;
                continue;
            }

            var values = ParseTuple(line);
            yield return (currentTable, values);

            if (line[^1] == ';')
                currentTable = null;
        }
    }

    public static string?[] ParseTuple(string line)
    {
        // Format: (val1,val2,...), or (val1,val2,...);
        var fields = new List<string?>(16);
        var i = 1; // skip leading '('
        var len = line.Length;
        var sb = new StringBuilder(64);

        while (i < len)
        {
            var c = line[i];

            if (c == '\'')
            {
                sb.Clear();
                i++; // skip opening quote
                while (i < len)
                {
                    var ch = line[i];
                    if (ch == '\\' && i + 1 < len)
                    {
                        var next = line[i + 1];
                        sb.Append(next switch
                        {
                            'n' => '\n',
                            'r' => '\r',
                            't' => '\t',
                            '0' => '\0',
                            '\\' => '\\',
                            '\'' => '\'',
                            '"' => '"',
                            _ => next,
                        });
                        i += 2;
                    }
                    else if (ch == '\'')
                    {
                        if (i + 1 < len && line[i + 1] == '\'')
                        {
                            sb.Append('\'');
                            i += 2;
                        }
                        else
                        {
                            i++; // skip closing quote
                            break;
                        }
                    }
                    else
                    {
                        sb.Append(ch);
                        i++;
                    }
                }
                fields.Add(sb.ToString());
                if (i < len && line[i] == ',') i++;
                else if (i < len && line[i] == ')') break;
            }
            else
            {
                var start = i;
                while (i < len && line[i] != ',' && line[i] != ')')
                    i++;
                var token = line.Substring(start, i - start);
                fields.Add(token.Equals("NULL", StringComparison.OrdinalIgnoreCase) ? null : token);
                if (i < len && line[i] == ',') i++;
                else if (i < len && line[i] == ')') break;
            }
        }

        return fields.ToArray();
    }

    public static long ParseLong(string? s, long fallback = 0) =>
        s is not null && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : fallback;

    public static decimal ParseDecimal(string? s, decimal fallback = 0m) =>
        s is not null && decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;

    public static bool ParseBit(string? s) => s == "1";

    public static DateTimeOffset? ParseLocalDateTime(string? s, TimeZoneInfo tz)
    {
        if (string.IsNullOrWhiteSpace(s))
            return null;
        if (!DateTime.TryParseExact(s, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return null;
        var offset = tz.GetUtcOffset(dt);
        return new DateTimeOffset(dt, offset).ToUniversalTime();
    }

    public static DateOnly? ParseDateOnly(string? s)
    {
        if (string.IsNullOrWhiteSpace(s) || s.Length < 10)
            return null;
        return DateOnly.TryParseExact(s.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d
            : null;
    }

    public static Guid? ParseGuid(string? s) =>
        s is not null && Guid.TryParse(s, out var g) ? g : null;
}
