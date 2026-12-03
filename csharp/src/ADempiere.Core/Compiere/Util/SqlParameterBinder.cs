using System.Data;
using System.Data.Common;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Binds Java-style positional <c>?</c> parameters to provider-neutral ADO.NET parameters named
/// <c>@p0</c>, <c>@p1</c>, … .
/// </summary>
/// <remarks>
/// The scanner leaves question marks inside single-quoted strings, double-quoted identifiers, backtick-quoted
/// identifiers, bracketed identifiers, line comments and block comments untouched. Native named parameters already
/// present in the SQL are preserved. This converts placeholder syntax; it is not a SQL dialect converter.
/// </remarks>
public static class SqlParameterBinder
{
    /// <summary>Converts positional placeholders and appends corresponding parameters to <paramref name="command"/>.</summary>
    /// <returns>SQL with positional placeholders rewritten as <c>@pN</c>.</returns>
    public static string Bind(DbCommand command, string sql, IReadOnlyList<object?>? values)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(sql);

        values ??= Array.Empty<object?>();

        var builder = new StringBuilder(sql.Length + values.Count * 3);
        var valueIndex = 0;
        var state = ScanState.Normal;

        for (var i = 0; i < sql.Length; i++)
        {
            var ch = sql[i];
            var next = i + 1 < sql.Length ? sql[i + 1] : '\0';

            switch (state)
            {
                case ScanState.Normal:
                    if (ch == '\'')
                    {
                        state = ScanState.SingleQuote;
                        builder.Append(ch);
                    }
                    else if (ch == '"')
                    {
                        state = ScanState.DoubleQuote;
                        builder.Append(ch);
                    }
                    else if (ch == '`')
                    {
                        state = ScanState.Backtick;
                        builder.Append(ch);
                    }
                    else if (ch == '[')
                    {
                        state = ScanState.Bracket;
                        builder.Append(ch);
                    }
                    else if (ch == '-' && next == '-')
                    {
                        state = ScanState.LineComment;
                        builder.Append(ch).Append(next);
                        i++;
                    }
                    else if (ch == '/' && next == '*')
                    {
                        state = ScanState.BlockComment;
                        builder.Append(ch).Append(next);
                        i++;
                    }
                    else if (ch == '?')
                    {
                        if (valueIndex >= values.Count)
                        {
                            throw new ArgumentException(
                                $"SQL contains more positional placeholders than parameters ({valueIndex + 1} placeholders, {values.Count} parameters).",
                                nameof(values));
                        }

                        var name = "@p" + valueIndex.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        builder.Append(name);
                        AddParameter(command, name, values[valueIndex]);
                        valueIndex++;
                    }
                    else
                    {
                        builder.Append(ch);
                    }

                    break;

                case ScanState.SingleQuote:
                    builder.Append(ch);
                    if (ch == '\'')
                    {
                        if (next == '\'')
                        {
                            builder.Append(next);
                            i++;
                        }
                        else
                        {
                            state = ScanState.Normal;
                        }
                    }

                    break;

                case ScanState.DoubleQuote:
                    builder.Append(ch);
                    if (ch == '"')
                    {
                        if (next == '"')
                        {
                            builder.Append(next);
                            i++;
                        }
                        else
                        {
                            state = ScanState.Normal;
                        }
                    }

                    break;

                case ScanState.Backtick:
                    builder.Append(ch);
                    if (ch == '`')
                    {
                        if (next == '`')
                        {
                            builder.Append(next);
                            i++;
                        }
                        else
                        {
                            state = ScanState.Normal;
                        }
                    }

                    break;

                case ScanState.Bracket:
                    builder.Append(ch);
                    if (ch == ']')
                    {
                        if (next == ']')
                        {
                            builder.Append(next);
                            i++;
                        }
                        else
                        {
                            state = ScanState.Normal;
                        }
                    }

                    break;

                case ScanState.LineComment:
                    builder.Append(ch);
                    if (ch is '\r' or '\n')
                    {
                        state = ScanState.Normal;
                    }

                    break;

                case ScanState.BlockComment:
                    if (ch == '*' && next == '/')
                    {
                        builder.Append(ch).Append(next);
                        i++;
                        state = ScanState.Normal;
                    }
                    else
                    {
                        builder.Append(ch);
                    }

                    break;
            }
        }

        if (valueIndex != values.Count)
        {
            throw new ArgumentException(
                $"SQL contains {valueIndex} positional placeholders but {values.Count} parameters were provided.",
                nameof(values));
        }

        return builder.ToString();
    }

    private static void AddParameter(DbCommand command, string name, object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? DBNull.Value;

        if (value is DateOnly dateOnly)
        {
            parameter.DbType = DbType.Date;
            parameter.Value = dateOnly.ToDateTime(TimeOnly.MinValue);
        }
        else if (value is TimeOnly timeOnly)
        {
            parameter.DbType = DbType.Time;
            parameter.Value = timeOnly.ToTimeSpan();
        }
        else if (value is Guid)
        {
            parameter.DbType = DbType.Guid;
        }

        command.Parameters.Add(parameter);
    }

    private enum ScanState
    {
        Normal,
        SingleQuote,
        DoubleQuote,
        Backtick,
        Bracket,
        LineComment,
        BlockComment
    }
}
