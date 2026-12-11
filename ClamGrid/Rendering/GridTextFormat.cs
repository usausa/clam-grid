namespace ClamGrid.Rendering;

using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

internal sealed class GridTextFormat : IEquatable<GridTextFormat>
{
    private readonly string? format;
    private readonly CompositeFormat? composite;

    public static GridTextFormat Default { get; } = new(null, null);

    public bool IsDefault => ReferenceEquals(this, Default);

    private GridTextFormat(string? format, CompositeFormat? composite)
    {
        this.format = format;
        this.composite = composite;
    }

    public static GridTextFormat Parse(string? format)
    {
        if (String.IsNullOrEmpty(format))
        {
            return Default;
        }

        if (!format.Contains('{', StringComparison.Ordinal))
        {
            return new GridTextFormat(format, null);
        }

        var composite = CompositeFormat.Parse(format);
        if (composite.MinimumArgumentCount > 1)
        {
            throw new FormatException("The composite format can refer only to the value as {0}.");
        }

        return new GridTextFormat(null, composite);
    }

    public string Format<T>(T value, IFormatProvider provider)
        where T : IFormattable =>
        composite is null ? value.ToString(format, provider) : String.Format(provider, composite, value);

    public string FormatValue<T>(T value, IFormatProvider provider)
    {
        if (composite is not null)
        {
            return String.Format(provider, composite, value);
        }

        if ((format is null) && typeof(T).IsPrimitive && ReferenceEquals(provider, CultureInfo.CurrentCulture))
        {
            return value!.ToString() ?? String.Empty;
        }

        var handler = new DefaultInterpolatedStringHandler(0, 1, provider, stackalloc char[64]);
        handler.AppendFormatted(value, format);
        return handler.ToStringAndClear();
    }

    public string Format(object? value, IFormatProvider provider)
    {
        if (value is null)
        {
            return String.Empty;
        }

        if (composite is not null)
        {
            return String.Format(provider, composite, value);
        }

        return value is IFormattable formattable ? formattable.ToString(format, provider) : Convert.ToString(value, provider) ?? String.Empty;
    }

    public bool Equals(GridTextFormat? other) => (other is not null) && (format == other.format) && (composite?.Format == other.composite?.Format);

    public override bool Equals(object? obj) => (obj is GridTextFormat other) && Equals(other);

    public override int GetHashCode() => HashCode.Combine(format, composite?.Format);
}
