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
    public void ModeOfTheGridIsPassedToAnAssignedViewAndTheBindingKeepsWorking()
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
        Assert.Equal(GridSelectionMode.MultipleToggle, grid.SelectionMode);
        Assert.Equal(GridSelectionMode.MultipleToggle, view.SelectionMode);

        // Act
        model.Mode = GridSelectionMode.None;

        // Assert
        Assert.Equal(GridSelectionMode.None, grid.SelectionMode);
        Assert.Equal(GridSelectionMode.None, view.SelectionMode);
    }

    [Theory]
    [InlineData(GridSelectionMode.None)]
    [InlineData(GridSelectionMode.SingleToggle)]
    [InlineData(GridSelectionMode.MultipleToggle)]
    public void ModeSetOnTheGridWinsOverEveryAssignedView(GridSelectionMode mode)
    {
        // Arrange
        using var first = CreateView(GridSelectionMode.SingleToggle);
        using var second = CreateView(GridSelectionMode.MultipleToggle);
        using var grid = new TestGridView();
        grid.SelectionMode = mode;
        grid.Attach(300, 200);

        // Act & Assert
        foreach (var view in new[] { first, second })
        {
            grid.ItemsSource = view;
            Assert.Equal(mode, grid.SelectionMode);
            Assert.Equal(mode, view.SelectionMode);
        }
    }

    [Fact]
    public void ModeOfTheViewIsShownWhileTheGridHasNoModeOfItsOwn()
    {
        // Arrange
        using var first = CreateView(GridSelectionMode.SingleToggle);
        using var second = CreateView(GridSelectionMode.None);
        using var third = CreateView(GridSelectionMode.MultipleToggle);
        using var grid = new TestGridView();
        grid.Attach(300, 200);

        // Act & Assert
        foreach (var (view, mode) in new[] { (first, GridSelectionMode.SingleToggle), (second, GridSelectionMode.None), (third, GridSelectionMode.MultipleToggle) })
        {
            grid.ItemsSource = view;
            Assert.Equal(mode, view.SelectionMode);
            Assert.Equal(mode, grid.GetValue(ClamGridView.SelectionModeProperty));
        }
    }

    [Fact]
    public void ModeSetToTheShownValueBelongsToTheGrid()
    {
        // Arrange
        using var first = CreateView(GridSelectionMode.SingleToggle);
        using var second = CreateView(GridSelectionMode.MultipleToggle);
        using var third = CreateView(GridSelectionMode.None);
        using var grid = new TestGridView();
        grid.ItemsSource = first;

        // Act
        grid.SelectionMode = GridSelectionMode.SingleToggle;
        grid.ItemsSource = second;

        // Assert
        Assert.Equal(GridSelectionMode.SingleToggle, second.SelectionMode);

        // Act
        grid.ClearValue(ClamGridView.SelectionModeProperty);
        grid.ItemsSource = third;

        // Assert
        Assert.Equal(GridSelectionMode.None, third.SelectionMode);
        Assert.Equal(GridSelectionMode.None, grid.SelectionMode);
    }

    [Fact]
    public void ModeOfTheGridFollowsTheViewAndIsCarriedToTheNextView()
    {
        // Arrange
        using var first = CreateView(GridSelectionMode.MultipleToggle);
        using var second = CreateView(GridSelectionMode.MultipleToggle);
        using var grid = new TestGridView();
        grid.SelectionMode = GridSelectionMode.SingleToggle;
        grid.Attach(300, 200);
        grid.ItemsSource = first;

        // Act
        first.SelectionMode = GridSelectionMode.None;
        grid.ItemsSource = second;

        // Assert
        Assert.Equal(GridSelectionMode.None, grid.SelectionMode);
        Assert.Equal(GridSelectionMode.None, second.SelectionMode);
    }

    [Fact]
    public void RefusedViewLeavesThePropertyUsable()
    {
        // Arrange
        using var view = CreateView(GridSelectionMode.MultipleToggle);
        using var grid = new TestGridView();
        grid.SelectionMode = GridSelectionMode.SingleToggle;
        var disposed = CreateView(GridSelectionMode.MultipleToggle);
        disposed.Dispose();

        // Act & Assert
        Assert.Throws<ObjectDisposedException>(() => grid.ItemsSource = disposed);
        Assert.Null(grid.ItemsSource);

        // Act
        grid.ItemsSource = view;

        // Assert
        Assert.Same(view, grid.DataView);
        Assert.Equal(GridSelectionMode.SingleToggle, view.SelectionMode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AModeRefusedInsideANotificationLeavesThePropertyUsable(bool attached)
    {
        // Arrange
        using var view = CreateView(GridSelectionMode.MultipleToggle);
        using var grid = new TestGridView();
        if (attached)
        {
            grid.Attach(300, 200);
        }

        grid.ItemsSource = view;
        var results = grid.RunInsideNotification(view, static x => x.SelectionMode = GridSelectionMode.SingleToggle);

        // Act
        view.SetSelected(0, true);

        // Assert
        Assert.IsType<InvalidOperationException>(Assert.Single(results));
        Assert.Equal(GridSelectionMode.MultipleToggle, grid.GetValue(ClamGridView.SelectionModeProperty));
        Assert.Equal(GridSelectionMode.MultipleToggle, view.SelectionMode);

        // Act
        grid.SelectionMode = GridSelectionMode.None;

        // Assert
        Assert.Equal(GridSelectionMode.None, grid.GetValue(ClamGridView.SelectionModeProperty));
        Assert.Equal(GridSelectionMode.None, view.SelectionMode);
    }

    [Fact]
    public void TheModeOfTheViewIsAcceptedInsideANotification()
    {
        // Arrange
        using var view = CreateView(GridSelectionMode.SingleToggle);
        using var next = CreateView(GridSelectionMode.MultipleToggle);
        using var grid = new TestGridView();
        grid.ItemsSource = view;
        var results = grid.RunInsideNotification(view, static x => x.SelectionMode = GridSelectionMode.SingleToggle);

        // Act
        view.SetSelected(0, true);
        grid.ItemsSource = next;

        // Assert
        Assert.Null(Assert.Single(results));
        Assert.Equal(GridSelectionMode.SingleToggle, next.SelectionMode);
    }

    [Fact]
    public void AModeRefusedByADisposedViewLeavesThePropertyUsable()
    {
        // Arrange
        var disposed = CreateView(GridSelectionMode.SingleToggle);
        using var next = CreateView(GridSelectionMode.None);
        using var grid = new TestGridView();
        grid.ItemsSource = disposed;
        disposed.Dispose();

        // Act & Assert
        Assert.Throws<ObjectDisposedException>(() => grid.SelectionMode = GridSelectionMode.MultipleToggle);
        Assert.Equal(GridSelectionMode.SingleToggle, grid.GetValue(ClamGridView.SelectionModeProperty));

        // Act
        grid.ItemsSource = next;

        // Assert
        Assert.Equal(GridSelectionMode.None, grid.SelectionMode);
        Assert.Equal(GridSelectionMode.None, next.SelectionMode);

        // Act
        grid.SelectionMode = GridSelectionMode.MultipleToggle;

        // Assert
        Assert.Equal(GridSelectionMode.MultipleToggle, grid.SelectionMode);
        Assert.Equal(GridSelectionMode.MultipleToggle, next.SelectionMode);
    }

    private static GridDataView<object> CreateView(GridSelectionMode mode) => new(new[] { new object(), new object() }) { SelectionMode = mode };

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
