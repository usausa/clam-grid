namespace ClamGrid;

using System.Runtime.CompilerServices;

internal sealed class GridRepeatedRow(object row, int number) : IEquatable<GridRepeatedRow>
{
    private readonly object row = row;
    private readonly int number = number;

    public bool Equals(GridRepeatedRow? other) => (other is not null) && ReferenceEquals(row, other.row) && (number == other.number);

    public override bool Equals(object? obj) => Equals(obj as GridRepeatedRow);

    public override int GetHashCode() => HashCode.Combine(RuntimeHelpers.GetHashCode(row), number);
}
