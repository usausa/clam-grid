namespace ClamGrid.Tests;

using System.Runtime.CompilerServices;

public sealed class GridDataViewFailureTests
{
    [Fact]
    public void FilterIsAppliedWhileTheSortFails()
    {
        // Arrange
        var fails = new StrongBox<bool>();
        using var view = new GridDataView<Row>(Rows(3, 1, 2), static x => x.Id);
        view.RegisterComparer("id", (left, right, _) => fails.Value ? throw new FormatException("bad value") : left.Id.CompareTo(right.Id));
        view.SortBy("id");
        var failed = 0;
        view.SortFailed += (_, _) => failed++;
        fails.Value = true;

        // Act
        view.Filter = static x => x.Id > 1;

        // Assert
        Assert.Equal([2, 3], Ids(view));
        Assert.Equal(0, failed);

        // Act
        view.Filter = null;

        // Assert
        Assert.Equal([1, 2, 3], Ids(view));
    }

    [Fact]
    public void FilterDoesNotSortAgain()
    {
        // Arrange
        var calls = 0;
        using var view = new GridDataView<Row>(Rows(3, 1, 2), static x => x.Id);
        view.SetSortCallback(["id"], (rows, _) =>
        {
            calls++;
            return rows.OrderBy(static x => x.Id);
        });
        view.SortBy("id");

        // Act
        view.Filter = static x => x.Id != 2;

        // Assert
        Assert.Equal(1, calls);
        Assert.Equal([1, 3], Ids(view));

        // Act
        view.Refresh();

        // Assert
        Assert.Equal(2, calls);
        Assert.Equal([1, 3], Ids(view));
    }

    [Fact]
    public void SourceRefusedByTheFilterLeavesThePreviousSourceTracked()
    {
        // Arrange
        var first = Rows(1, 2);
        var second = Rows(3, 4);
        using var view = new GridDataView<Row>(first, static x => x.Id);
        view.Filter = static x => x.Id < 4 ? true : throw new FormatException("bad value");

        // Act & Assert
        Assert.Throws<FormatException>(() => view.SetSource(second));
        Assert.Equal([1, 2], Ids(view));

        // Act
        first.Add(new Row(0));
        second.RemoveAt(1);

        // Assert
        Assert.Equal([1, 2, 0], Ids(view));

        // Act
        view.SetSource(second);
        second.Add(new Row(-1));
        var changes = 0;
        view.Changed += (_, _) => changes++;
        first.Clear();

        // Assert
        Assert.Equal([3, -1], Ids(view));
        Assert.Equal(0, changes);
    }

    [Fact]
    public void SourceIsNotRestoredWhenAChangedHandlerThrows()
    {
        // Arrange
        var rows = Rows(3);
        using var view = new GridDataView<Row>(Rows(1), static x => x.Id);
        var throws = true;
        view.Changed += (_, _) =>
        {
            if (throws)
            {
                throws = false;
                throw new FormatException("handler");
            }
        };

        // Act & Assert
        Assert.Throws<FormatException>(() => view.SetSource(rows));

        // Act
        rows.Add(new Row(4));

        // Assert
        Assert.Equal([3, 4], Ids(view));
    }

    [Fact]
    public void ResumeRefusedByTheFilterCanBeRepeated()
    {
        // Arrange
        var rows = Rows(1);
        using var view = new GridDataView<Row>(rows, static x => x.Id);
        view.Filter = static x => x.Id != 99 ? true : throw new FormatException("bad value");
        view.Suspend();
        rows.Add(new Row(99));

        // Act & Assert
        Assert.Throws<FormatException>(view.Resume);

        // Act
        rows[1] = new Row(2);

        // Assert
        Assert.Equal([1], Ids(view));

        // Act
        view.Resume();
        rows.Add(new Row(3));

        // Assert
        Assert.Equal([1, 2, 3], Ids(view));
    }

    [Fact]
    public void RowsAreObservedAgainWhenTheSortFailsOnResume()
    {
        // Arrange
        var rows = Rows(3, 1);
        using var view = CreateStrictView(rows);
        view.Suspend();
        rows.Add(new Row(99));
        view.Resume();

        // Act
        rows[0].Id = 0;

        // Assert
        Assert.Equal([0, 1], Ids(view));
    }

    [Fact]
    public void ResetFollowedByAnotherChangeStaysAReset()
    {
        // Arrange
        using var view = CreateStrictView(Rows());
        var rows = Rows(3, 99, 1);
        view.SortFailed += (_, _) => rows.RemoveAt(1);
        var kinds = new List<GridDataChangeKind>();
        view.Changed += (_, e) => kinds.Add(e.Kind);

        // Act
        view.SetSource(rows);

        // Assert
        Assert.Equal([1, 3], Ids(view));
        Assert.Equal([GridDataChangeKind.Reset], kinds);
    }

    [Fact]
    public void FilterShowsTheRowAddedDuringASortFailureWhenTheSortWorksAgain()
    {
        // Arrange
        var fails = new StrongBox<bool>();
        var rows = Rows(3, 1);
        using var view = new GridDataView<Row>(rows, static x => x.Id);
        view.RegisterComparer("id", (left, right, _) => fails.Value ? throw new FormatException("bad value") : left.Id.CompareTo(right.Id));
        view.SortBy("id");
        fails.Value = true;
        rows.Add(new Row(2));
        fails.Value = false;

        // Act
        view.Filter = static x => x.Id > 1;

        // Assert
        Assert.Equal([2, 3], Ids(view));
    }

    [Theory]
    [InlineData("sort", new[] { 99, 3, 1 })]
    [InlineData("source", new[] { 1, 3 })]
    [InlineData("row", new[] { 1, 2, 3 })]
    public void RowsKeepTheirOrderInTheNextSortAfterAFailureIsRecovered(string recoveredBy, int[] expected)
    {
        // Arrange
        var rows = Rows(3, 1);
        using var view = CreateStrictView(rows);
        view.RegisterComparer("reverse", static (left, right, _) => right.Id.CompareTo(left.Id));
        view.RegisterComparer("same", static (_, _, _) => 0);
        rows.Add(new Row(99));

        // Act
        switch (recoveredBy)
        {
            case "sort":
                view.RestoreSortOrders([new GridSortOrder("reverse")]);
                break;
            case "source":
                rows.RemoveAt(2);
                break;
            default:
                rows[2].Id = 2;
                rows[0].Touch();
                break;
        }

        // Assert
        Assert.Equal(expected, Ids(view));

        // Act
        view.RestoreSortOrders([new GridSortOrder("same")]);

        // Assert
        Assert.Equal(expected, Ids(view));
    }

    [Fact]
    public void RowsCorrectedByTheSortFailedHandlerAreShown()
    {
        // Arrange
        var rows = Rows(3, 1);
        using var view = CreateStrictView(rows);
        view.SortFailed += (_, _) => rows[^1] = new Row(2);

        // Act
        rows.Add(new Row(99));

        // Assert
        Assert.Equal([1, 2, 3], Ids(view));
    }

    [Fact]
    public void EveryBadRowRemovedByTheSortFailedHandlerIsFollowed()
    {
        // Arrange
        var rows = Rows(3, 1);
        using var view = CreateStrictView(Rows());
        view.SortFailed += (_, _) => rows.Remove(rows.First(static x => x.Id == 99));
        rows.Add(new Row(99));
        rows.Add(new Row(99));

        // Act
        view.SetSource(rows);

        // Assert
        Assert.Equal([1, 3], Ids(view));
    }

    [Fact]
    public void RowsCorrectedByTheSortFailedHandlerAreShownOnResume()
    {
        // Arrange
        var rows = Rows(3, 1);
        using var view = CreateStrictView(rows);
        view.SortFailed += (_, _) => rows.RemoveAt(rows.Count - 1);
        view.Suspend();
        rows.Add(new Row(2));
        rows.Add(new Row(99));

        // Act
        view.Resume();

        // Assert
        Assert.Equal([1, 2, 3], Ids(view));

        // Act
        rows.Add(new Row(0));

        // Assert
        Assert.Equal([0, 1, 2, 3], Ids(view));
    }

    [Fact]
    public void RowAddedToTheNewSourceByAChangedHandlerIsShown()
    {
        // Arrange
        var rows = Rows(1);
        using var view = new GridDataView<Row>(Rows(), static x => x.Id);
        view.Changed += (_, e) =>
        {
            if (e.Kind == GridDataChangeKind.Reset)
            {
                rows.Add(new Row(2));
            }
        };

        // Act
        view.SetSource(rows);

        // Assert
        Assert.Equal([1, 2], Ids(view));
    }

    [Fact]
    public void AddedRowIsNotLostWhenARowChangesDuringTheSort()
    {
        // Arrange
        var rows = Rows(3, 1);
        var touch = new StrongBox<bool>();
        using var view = new GridDataView<Row>(rows, static x => x.Id);
        view.RegisterComparer("id", (left, right, _) =>
        {
            if (touch.Value)
            {
                touch.Value = false;
                rows[0].Touch();
            }

            return left.Id.CompareTo(right.Id);
        });
        view.SortBy("id");
        touch.Value = true;
        var kinds = new List<GridDataChangeKind>();
        view.Changed += (_, e) => kinds.Add(e.Kind);

        // Act
        rows.Add(new Row(2));

        // Assert
        Assert.Equal([1, 2, 3], Ids(view));
        Assert.Equal([GridDataChangeKind.Add], kinds);

        // Arrange
        touch.Value = true;

        // Act
        view.SetSource(Rows(9, 8));

        // Assert
        Assert.Equal([8, 9], Ids(view));
    }

    [Fact]
    public void RowAddedDuringASortFailureIsShownByTheNextSort()
    {
        // Arrange
        var rows = Rows(3, 1);
        using var view = CreateStrictView(rows);
        view.RegisterComparer("reverse", static (left, right, _) => right.Id.CompareTo(left.Id));
        rows.Add(new Row(99));

        // Assert
        Assert.Equal([1, 3], Ids(view));

        // Act
        var result = view.RestoreSortOrders([new GridSortOrder("reverse")]);

        // Assert
        Assert.Equal(GridSortStatus.Applied, result.Status);
        Assert.Equal([99, 3, 1], Ids(view));
    }

    [Fact]
    public void RowChangesAreStillShownAfterASortFailure()
    {
        // Arrange
        var rows = Rows(3, 1);
        using var view = CreateStrictView(rows);
        rows.Add(new Row(99));
        var kinds = new List<GridDataChangeKind>();
        var failed = 0;
        view.Changed += (_, e) => kinds.Add(e.Kind);
        view.SortFailed += (_, _) => failed++;

        // Act
        rows[0].Touch();

        // Assert
        Assert.Equal([GridDataChangeKind.Item], kinds);
        Assert.Equal([1, 3], Ids(view));
        Assert.Equal(0, failed);

        // Act
        rows[2].Id = 2;
        rows[0].Touch();

        // Assert
        Assert.Equal([1, 2, 3], Ids(view));
    }

    [Fact]
    public void RowAddedDuringASortFailureIsShownWhenTheBadRowIsCorrected()
    {
        // Arrange
        var rows = Rows(3, 1);
        using var view = CreateStrictView(rows);
        rows[1].Id = 99;
        rows.Add(new Row(2));

        // Assert
        Assert.Equal(2, view.Count);

        // Act
        rows[1].Id = 4;

        // Assert
        Assert.Equal([2, 3, 4], Ids(view));
    }

    [Fact]
    public void SuspendInTheSortFailedHandlerIsKeptByResume()
    {
        // Arrange
        var rows = Rows(3, 1);
        using var view = CreateStrictView(rows);
        view.Suspend();
        rows.Add(new Row(99));
        view.SortFailed += static (sender, _) => ((GridDataView<Row>)sender!).Suspend();
        var changes = 0;
        view.Changed += (_, _) => changes++;

        // Act
        view.Resume();
        rows[0].Touch();

        // Assert
        Assert.Equal(0, changes);
    }

    private static GridDataView<Row> CreateStrictView(IEnumerable<Row> rows)
    {
        var view = new GridDataView<Row>(rows);
        view.RegisterComparer("id", static (left, right, _) => (left.Id == 99) || (right.Id == 99) ? throw new FormatException("bad value") : left.Id.CompareTo(right.Id));
        view.SortBy("id");
        return view;
    }

    private static int[] Ids(IEnumerable<Row> view) => view.Select(static x => x.Id).ToArray();

    private static ObservableCollection<Row> Rows(params int[] ids) => [with(ids.Select(static x => new Row(x)))];

    private sealed class Row(int id) : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public int Id
        {
            get;
            set
            {
                field = value;
                Touch();
            }
        } = id;

        public void Touch() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Id)));
    }
}
