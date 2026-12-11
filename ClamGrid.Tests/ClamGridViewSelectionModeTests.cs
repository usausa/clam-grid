namespace ClamGrid.Tests;

public sealed class ClamGridViewSelectionModeTests
{
    [Fact]
    public void SelectionModeIsAppliedThroughAStyle()
    {
        // Arrange
        var style = new Style(typeof(ClamGridView));
        style.Setters.Add(new Setter { Property = ClamGridView.SelectionModeProperty, Value = GridSelectionMode.SingleToggle });
        using var grid = new ClamGridView();
        grid.ItemsSource = new[] { new object(), new object() };

        // Act
        grid.Style = style;

        // Assert
        Assert.Equal(GridSelectionMode.SingleToggle, grid.SelectionMode);
        Assert.Equal(GridSelectionMode.SingleToggle, grid.DataView?.SelectionMode);
    }

    [Fact]
    public void SelectionModeFollowsEveryChangeOfABinding()
    {
        // Arrange
        var model = new Model();
        using var grid = new TestGridView();
        grid.ItemsSource = new[] { new object(), new object() };
        grid.Attach(300, 200);
        grid.SetBinding(ClamGridView.SelectionModeProperty, new Binding(nameof(Model.Mode)));
        grid.BindingContext = model;

        // Act & Assert
        foreach (var mode in new[] { GridSelectionMode.SingleToggle, GridSelectionMode.None, GridSelectionMode.MultipleToggle })
        {
            model.Mode = mode;
            Assert.Equal(mode, grid.SelectionMode);
            Assert.Equal(mode, grid.DataView?.SelectionMode);
        }
    }

    [Fact]
    public void ModeOfAnAssignedViewIsShownWithoutBreakingTheBinding()
    {
        // Arrange
        var model = new Model();
        using var view = new GridDataView<object>(new[] { new object() });
        view.SelectionMode = GridSelectionMode.SingleToggle;
        using var grid = new TestGridView();
        grid.Attach(300, 200);
        grid.SetBinding(ClamGridView.SelectionModeProperty, new Binding(nameof(Model.Mode)));
        grid.BindingContext = model;

        // Act
        grid.ItemsSource = view;

        // Assert
        Assert.Equal(GridSelectionMode.SingleToggle, grid.SelectionMode);

        // Act
        model.Mode = GridSelectionMode.None;

        // Assert
        Assert.Equal(GridSelectionMode.None, grid.SelectionMode);
        Assert.Equal(GridSelectionMode.None, view.SelectionMode);
    }

    private sealed class Model : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public GridSelectionMode Mode
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Mode)));
            }
        } = GridSelectionMode.MultipleToggle;
    }
}
