namespace ClamGrid.Tests;

using System.Reflection;
using System.Windows.Input;

public sealed class ClamGridViewThreadTests
{
    private static readonly object FirstRow = new();

    private static readonly Dictionary<BindableProperty, object> Changes = new()
    {
        [ClamGridView.ItemsSourceProperty] = new[] { new object() },
        [ClamGridView.SelectionModeProperty] = GridSelectionMode.SingleToggle,
        [ClamGridView.EmptyTextProperty] = "Empty",
        [ClamGridView.ValueAccessorsProperty] = new GridValueAccessorCollection<object>(),
        [ClamGridView.FrozenColumnCountProperty] = 1,
        [ClamGridView.ColumnStatesProperty] = new[] { new GridColumnState("b", true), new GridColumnState("a", true) },
        [ClamGridView.SortOrdersProperty] = new[] { new GridSortOrder("a", true) },
        [ClamGridView.SelectedKeysProperty] = new[] { FirstRow },
        [ClamGridView.AllowColumnResizingProperty] = false,
        [ClamGridView.AllowColumnConfigurationProperty] = false,
        [ClamGridView.IsReadOnlyProperty] = false,
        [ClamGridView.AllowRowDraggingProperty] = true,
        [ClamGridView.RowMoverProperty] = new RowMover(),
        [ClamGridView.FontFamilyProperty] = "sans-serif",
        [ClamGridView.FontSizeProperty] = 20d,
        [ClamGridView.HorizontalPaddingProperty] = 12d,
        [ClamGridView.VerticalPaddingProperty] = 12d,
        [ClamGridView.RowHeightProperty] = 40d,
        [ClamGridView.HeaderHeightProperty] = 40d,
        [ClamGridView.RowHeaderWidthProperty] = 60d,
        [ClamGridView.ScrollBarThicknessProperty] = 6d,
        [ClamGridView.GridLineWidthProperty] = 2d,
        [ClamGridView.ColumnHeadersVisibleProperty] = false,
        [ClamGridView.RowHeadersVisibleProperty] = false,
        [ClamGridView.HorizontalLinesVisibleProperty] = false,
        [ClamGridView.VerticalLinesVisibleProperty] = false,
        [ClamGridView.ScrollBarVisibleProperty] = false,
        [ClamGridView.CornerTextProperty] = "No",
        [ClamGridView.RowHeaderAlignmentProperty] = TextAlignment.Start,
        [ClamGridView.TextColorProperty] = Colors.Red,
        [ClamGridView.EmptyTextColorProperty] = Colors.Red,
        [ClamGridView.AlternatingRowBackgroundProperty] = Colors.Red,
        [ClamGridView.HeaderBackgroundProperty] = Colors.Red,
        [ClamGridView.HeaderTextColorProperty] = Colors.Red,
        [ClamGridView.RowHeaderBackgroundProperty] = Colors.Red,
        [ClamGridView.GridLineColorProperty] = Colors.Red,
        [ClamGridView.FrozenLineColorProperty] = Colors.Red,
        [ClamGridView.ScrollBarColorProperty] = Colors.Red,
        [ClamGridView.SelectedBackgroundProperty] = Colors.Red,
        [ClamGridView.SelectedTextColorProperty] = Colors.Red,
        [ClamGridView.AscendingHeaderBackgroundProperty] = Colors.Red,
        [ClamGridView.DescendingHeaderBackgroundProperty] = Colors.Red,
        [ClamGridView.AscendingSortMarkProperty] = "A",
        [ClamGridView.DescendingSortMarkProperty] = "D",
        [ClamGridView.SortMarkPositionProperty] = GridSortMarkPosition.End,
        [ClamGridView.SortPriorityVisibleProperty] = true,
        [ClamGridView.RowBackgroundProperty] = (Func<object, Color?>)(static _ => null),
        [ClamGridView.CellColorsProperty] = (Func<GridCellColorContext, GridColors>)(static _ => default),
        [ClamGridView.ColumnHeaderColorsProperty] = (Func<GridColumnHeaderColorContext, GridColors>)(static _ => default),
        [ClamGridView.RowHeaderColorsProperty] = (Func<GridRowHeaderColorContext, GridColors>)(static _ => default),
        [ClamGridView.RowHeaderTextProperty] = (Func<GridRowHeaderTextContext, string>)(static _ => "r")
    };

    public static TheoryData<string> PropertyNames => [.. Changes.Keys.Select(static x => x.PropertyName)];

    [Theory]
    [MemberData(nameof(PropertyNames))]
    public void AChangeFromAnotherThreadIsRefusedAndThePropertyCanBeSetAgain(string name)
    {
        // Arrange
        var (property, value) = Changes.Single(x => x.Key.PropertyName == name);
        using var grid = CreateGrid();
        var before = grid.GetValue(property);
        var changed = 0;
        grid.PropertyChanged += (_, e) => changed += e.PropertyName == name ? 1 : 0;

        // Act
        var failure = grid.RunOnAnotherThread(x => x.SetValue(property, value));

        // Assert
        Assert.IsType<InvalidOperationException>(failure);
        Assert.Equal(0, changed);
        Assert.Equal(before, grid.GetValue(property));

        // Act
        grid.SetValue(property, value);

        // Assert
        Assert.NotEqual(0, changed);
        Assert.Equal(value, grid.GetValue(property));
    }

    [Fact]
    public void EveryPropertyThatChangesTheGridIsChecked()
    {
        // Arrange
        var declared = typeof(ClamGridView)
            .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Select(static x => x.GetValue(null))
            .OfType<BindableProperty>()
            .Where(static x => (x.ReturnType != typeof(ICommand)) && (x != ClamGridView.SortCycleProperty))
            .Select(static x => x.PropertyName);

        // Act & Assert
        Assert.Equal(declared.Order(), Changes.Keys.Select(static x => x.PropertyName).Order());
    }

    [Theory]
    [InlineData(GridSelectionMode.MultipleToggle)]
    [InlineData(GridSelectionMode.SingleToggle)]
    public void ARefusedSelectionModeDoesNotOverrideTheModeOfTheNextView(GridSelectionMode mode)
    {
        // Arrange
        using var first = new GridDataView<object>(new[] { new object() });
        first.SelectionMode = GridSelectionMode.SingleToggle;
        using var second = new GridDataView<object>(new[] { new object() });
        second.SelectionMode = GridSelectionMode.None;
        using var grid = CreateGrid();
        grid.ItemsSource = first;

        // Act
        var failure = grid.RunOnAnotherThread(x => x.SelectionMode = mode);
        grid.ItemsSource = second;

        // Assert
        Assert.IsType<InvalidOperationException>(failure);
        Assert.Equal(GridSelectionMode.None, second.SelectionMode);
        Assert.Equal(GridSelectionMode.None, grid.SelectionMode);
    }

    [Fact]
    public void ARefusedProviderIsNotAskedForTheAccessors()
    {
        // Arrange
        using var grid = CreateGrid();
        grid.ColumnDefinitions.Add(new GridColumn { Key = "c" });
        var provider = new CountingProvider();

        // Act
        var failure = grid.RunOnAnotherThread(x => x.ValueAccessors = provider);

        // Assert
        Assert.IsType<InvalidOperationException>(failure);
        Assert.Equal(0, provider.Requests);
    }

    [Fact]
    public void TheStatesCanBeReadFromAnotherThread()
    {
        // Arrange
        using var grid = CreateGrid();
        IReadOnlyList<GridColumnState>? states = null;

        // Act
        var failure = grid.RunOnAnotherThread(x => states = x.ColumnStates);

        // Assert
        Assert.Null(failure);
        Assert.Equal(["a", "b"], states?.Select(static x => x.Key));
    }

    private static TestGridView CreateGrid()
    {
        var grid = new TestGridView { ItemsSource = new[] { FirstRow, new object() } };
        grid.ColumnDefinitions.Add(new GridColumn("a", "A", new GridValueAccessor<object, string>(static _ => "a")));
        grid.ColumnDefinitions.Add(new GridColumn("b", "B", new GridValueAccessor<object, string>(static _ => "b")));
        return grid;
    }

    private sealed class RowMover : IGridRowMover
    {
        public bool CanMove => true;

        public bool Move(object rowKey, int targetIndex) => false;
    }

    private sealed class CountingProvider : IGridValueAccessorProvider
    {
        public int Requests { get; private set; }

        public IGridValueAccessor? GetValueAccessor(string key)
        {
            Requests++;
            return null;
        }
    }
}
