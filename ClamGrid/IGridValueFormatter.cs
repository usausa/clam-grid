namespace ClamGrid;

using ClamGrid.Rendering;

internal interface IGridValueFormatter
{
    string Format(object item, GridTextFormat format, IFormatProvider provider);
}
