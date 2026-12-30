using System.Globalization;

namespace Klyroo.Charts;

/// <summary>What a <see cref="ChartValue"/> holds, which decides the scale an axis picks when none is asked for.</summary>
public enum ChartValueKind
{
    /// <summary>No value: a null, or a number that is not finite. A line breaks there and a bar is not drawn.</summary>
    None,
    /// <summary>A number, placed on a linear scale by default.</summary>
    Number,
    /// <summary>A date and time, placed on a time scale by default.</summary>
    Time,
    /// <summary>A text, placed on a scale of categories.</summary>
    Category,
}

/// <summary>
/// One value read from a row by a channel of a mark: a number, a date or a text. Channels are typed lambdas (<c>r =&gt; r.Revenue</c>) and the
/// conversions below turn their result into this type, with no reflection and no boxing, so a chart works with NativeAOT and trimming.
/// </summary>
public readonly record struct ChartValue : IComparable<ChartValue>
{
    private readonly double _number;
    private readonly long _ticks;
    private readonly string? _text;

    private ChartValue(ChartValueKind kind, double number, long ticks, string? text)
    {
        Kind = kind;
        _number = number;
        _ticks = ticks;
        _text = text;
    }

    /// <summary>What the value is.</summary>
    public ChartValueKind Kind { get; }

    /// <summary>Whether there is no value.</summary>
    public bool IsNone => Kind == ChartValueKind.None;

    /// <summary>The value on a numeric scale: the number itself, the ticks of a date, or <see cref="double.NaN"/> for a text or no value.</summary>
    public double Number => Kind switch
    {
        ChartValueKind.Number => _number,
        ChartValueKind.Time => _ticks,
        _ => double.NaN,
    };

    /// <summary>The date and time of a <see cref="ChartValueKind.Time"/> value, as the clock showed it; the default date for any other kind.</summary>
    public DateTime Time => Kind == ChartValueKind.Time ? new DateTime(_ticks) : default;

    /// <summary>A number. One that is not finite becomes no value.</summary>
    public static ChartValue Of(double value) => double.IsFinite(value) ? new(ChartValueKind.Number, value == 0 ? 0 : value, 0, null) : default;

    /// <summary>A date and time, as its clock shows it: the kind and the offset are not used.</summary>
    public static ChartValue Of(DateTime value) => new(ChartValueKind.Time, 0, value.Ticks, null);

    /// <summary>A text, or no value for null.</summary>
    public static ChartValue Of(string? value) => value is null ? default : new(ChartValueKind.Category, 0, 0, value);

    /// <summary>Converts a number.</summary>
    public static implicit operator ChartValue(double value) => Of(value);
    /// <summary>Converts a number, or null to no value.</summary>
    public static implicit operator ChartValue(double? value) => value is { } v ? Of(v) : default;
    /// <summary>Converts a number.</summary>
    public static implicit operator ChartValue(float value) => Of(value);
    /// <summary>Converts a number, or null to no value.</summary>
    public static implicit operator ChartValue(float? value) => value is { } v ? Of(v) : default;
    /// <summary>Converts a number.</summary>
    public static implicit operator ChartValue(decimal value) => Of((double)value);
    /// <summary>Converts a number, or null to no value.</summary>
    public static implicit operator ChartValue(decimal? value) => value is { } v ? Of((double)v) : default;
    /// <summary>Converts a number.</summary>
    public static implicit operator ChartValue(int value) => Of((double)value);
    /// <summary>Converts a number, or null to no value.</summary>
    public static implicit operator ChartValue(int? value) => value is { } v ? Of((double)v) : default;
    /// <summary>Converts a number.</summary>
    public static implicit operator ChartValue(long value) => Of((double)value);
    /// <summary>Converts a number, or null to no value.</summary>
    public static implicit operator ChartValue(long? value) => value is { } v ? Of((double)v) : default;
    /// <summary>Converts a date and time.</summary>
    public static implicit operator ChartValue(DateTime value) => Of(value);
    /// <summary>Converts a date and time, or null to no value.</summary>
    public static implicit operator ChartValue(DateTime? value) => value is { } v ? Of(v) : default;
    /// <summary>Converts a date and time with its offset: the chart shows the time of its own clock.</summary>
    public static implicit operator ChartValue(DateTimeOffset value) => Of(value.DateTime);
    /// <summary>Converts a date and time with its offset, or null to no value.</summary>
    public static implicit operator ChartValue(DateTimeOffset? value) => value is { } v ? Of(v.DateTime) : default;
    /// <summary>Converts a date.</summary>
    public static implicit operator ChartValue(DateOnly value) => Of(value.ToDateTime(TimeOnly.MinValue));
    /// <summary>Converts a date, or null to no value.</summary>
    public static implicit operator ChartValue(DateOnly? value) => value is { } v ? Of(v.ToDateTime(TimeOnly.MinValue)) : default;
    /// <summary>Converts a text, or null to no value.</summary>
    public static implicit operator ChartValue(string? value) => Of(value);

    /// <summary>Orders no value first, then numbers, dates and texts, each in its own order.</summary>
    public int CompareTo(ChartValue other)
    {
        if (Kind != other.Kind) return Kind.CompareTo(other.Kind);
        return Kind switch
        {
            ChartValueKind.Number => _number.CompareTo(other._number),
            ChartValueKind.Time => _ticks.CompareTo(other._ticks),
            ChartValueKind.Category => string.CompareOrdinal(_text, other._text),
            _ => 0,
        };
    }

    /// <summary>The value as a reader sees it.</summary>
    /// <param name="format">A .NET format string for a number or a date; null picks up to three decimals, or the short date with the time when there is one.</param>
    /// <param name="culture">The culture that writes it.</param>
    public string ToText(string? format, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        return Kind switch
        {
            ChartValueKind.Number => format is not null ? _number.ToString(format, culture)
                : _number != 0 && Math.Abs(_number) < 0.001 ? _number.ToString("G3", culture)
                : _number.ToString("#,##0.###", culture),
            ChartValueKind.Time => Time.ToString(format ?? (_ticks % TimeSpan.TicksPerDay == 0 ? "d" : "g"), culture),
            ChartValueKind.Category => _text!,
            _ => "",
        };
    }

    /// <summary>The value in the invariant culture.</summary>
    public override string ToString() => ToText(null, CultureInfo.InvariantCulture);
}
