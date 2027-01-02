namespace ClamGrid.Tests;

public sealed class GridDataViewItemChangeTests
{
    [Theory]
    [InlineData(true, 1)]
    [InlineData(true, 2)]
    [InlineData(true, 3)]
    [InlineData(false, 4)]
    [InlineData(false, 5)]
    [InlineData(false, 6)]
    public void ChangedRowsEndWhereAFullRebuildPutsThem(bool keyed, uint seed)
    {
        // Arrange
        var random = new Sequence(seed);
        var rows = new ObservableCollection<Row>(Enumerable.Range(0, 30).Select(x => new Row(x) { Name = random.Next(8), Group = random.Next(4) }));
        using var view = CreateView(rows, keyed);
        var expected = rows.ToList();
        var nextId = rows.Count;
        GridDataChangedEventArgs? last = null;
        view.Changed += (_, e) => last = e;

        for (var step = 0; step < 2000; step++)
        {
            // Act
            var before = view.ToArray();
            var changesItem = false;
            switch (random.Next(20))
            {
                case 0:
                    rows.Insert(random.Next(rows.Count + 1), new Row(nextId++) { Name = random.Next(8), Group = random.Next(4) });
                    expected = Sort(rows, view.SortOrders);
                    break;
                case 1 when rows.Count > 10:
                    rows.RemoveAt(random.Next(rows.Count));
                    expected = Sort(rows, view.SortOrders);
                    break;
                case 2:
                    var orders = CreateOrders(random.Next(4));
                    view.RestoreSortOrders(orders);
                    expected = Sort(orders.Length == 0 ? rows : expected, orders);
                    break;
                case 3:
                    view.Filter = random.Next(3) == 0 ? null : static x => x.Group != 0;
                    break;
                case 4:
                    view.SetSelected(random.Next(view.Count), true);
                    break;
                default:
                    var row = rows[random.Next(rows.Count)];
                    changesItem = true;
                    if (random.Next(2) == 0)
                    {
                        row.Name = random.Next(8);
                    }
                    else
                    {
                        row.Group = random.Next(4);
                    }

                    expected = Sort(expected, view.SortOrders);
                    break;
            }

            // Assert
            var context = $"step {step}";
            var visible = expected.Where(x => view.Filter?.Invoke(x) ?? true).ToArray();
            Assert.True(visible.SequenceEqual(view), context);
            Assert.True(visible.SequenceEqual(view.Items), context);
            Assert.Equal(rows.Count, view.SourceCount);
            for (var i = 0; i < visible.Length; i++)
            {
                object key = keyed ? visible[i].Id : visible[i];
                Assert.True(Equals(key, view.GetRowKey(i)) && (view.IndexOfKey(key) == i), context);
            }

            if (changesItem)
            {
                Assert.Equal((GridDataChangeKind.Item, !before.SequenceEqual(visible)), (last!.Kind, last.OrderChanged));
            }
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void AChangeReadsTheKeyAndTheFilterOfTheChangedRowOnly(bool sorted, bool filtered)
    {
        // Arrange
        var rows = new ObservableCollection<Row>(Enumerable.Range(0, 1000).Select(static x => new Row(x) { Name = x, Group = 1 }));
        var probe = new Probe();
        using var view = new GridDataView<Row>(rows, x =>
        {
            probe.Read++;
            return x.Id;
        });
        view.RegisterComparer("name", (left, right, _) =>
        {
            probe.Compared++;
            return left.Name.CompareTo(right.Name);
        });
        if (sorted)
        {
            view.SortBy("name");
        }

        if (filtered)
        {
            view.Filter = x =>
            {
                probe.Tested++;
                return x.Group > 0;
            };
        }

        (probe.Read, probe.Compared, probe.Tested) = (0, 0, 0);

        // Act
        rows[500].Name = 900;

        // Assert
        Assert.Equal((1, filtered ? 1 : 0), (probe.Read, probe.Tested));
        Assert.InRange(probe.Compared, sorted ? 1 : 0, sorted ? 1050 : 0);
        Assert.Same(rows[500], view[sorted ? 899 : 500]);
    }

    [Theory]
    [InlineData(false, 7)]
    [InlineData(true, 8)]
    public void RowsWrittenBeforeTheirNotificationsEndInOrder(bool filtered, uint seed)
    {
        // Arrange
        var random = new Sequence(seed);
        var rows = new ObservableCollection<QuietRow>(Enumerable.Range(0, 30).Select(static x => new QuietRow { Name = x }));
        using var view = new GridDataView<QuietRow>(rows);
        view.RegisterSort("name", static x => x.Name);
        view.SortBy("name");
        view.Filter = filtered ? static x => x.Name % 3 != 0 : null;

        for (var step = 0; step < 300; step++)
        {
            // Act
            var changed = Enumerable.Range(0, 4).Select(_ => rows[random.Next(rows.Count)]).ToArray();
            foreach (var row in changed)
            {
                row.Name = random.Next(100);
            }

            foreach (var row in changed)
            {
                row.Notify();
            }

            // Assert
            Assert.Equal(rows.Select(static x => x.Name).Where(x => !filtered || (x % 3 != 0)).Order(), view.Select(static x => x.Name));
        }
    }

    [Fact]
    public void RowsChangedDuringAFailedSortMoveWhenItWorksAgain()
    {
        // Arrange
        var rows = CreateRows(1, 2, 3, 4, 5);
        using var view = new GridDataView<Row>(rows, static x => x.Id);
        view.RegisterComparer("name", static (left, right, _) => (left.Name < 0) || (right.Name < 0) ? throw new NotSupportedException() : left.Name.CompareTo(right.Name));
        view.SortBy("name");
        view.Filter = static x => x.Group >= 0;
        rows[2].Name = -1;
        rows[0].Name = 9;
        rows[1].Group = -1;

        // Act
        rows[2].Name = 3;

        // Assert
        Assert.Equal([rows[2], rows[3], rows[4], rows[0]], view);
    }

    [Fact]
    public void AChangeAfterTheSortCallbackIsClearedUsesTheRegisteredSort()
    {
        // Arrange
        var rows = CreateRows(0, 1, 2, 3);
        using var view = CreateView(rows, true);
        view.SetSortCallback(["name"], static (items, _) => items.OrderByDescending(static x => x.Name));
        view.SortBy("name");
        view.ClearSortCallback();

        // Act
        rows[0].Name = 9;

        // Assert
        Assert.Equal([rows[1], rows[2], rows[3], rows[0]], view);
    }

    [Fact]
    public void AChangeAfterAComparerIsRegisteredAgainUsesTheNewOne()
    {
        // Arrange
        var rows = CreateRows(0, 1, 2, 3);
        using var view = CreateView(rows, true);
        view.SortBy("name");
        rows[0].Name = 5;
        view.RegisterComparer("name", static (left, right, _) => right.Name.CompareTo(left.Name));

        // Act
        rows[1].Name = 4;

        // Assert
        Assert.Equal([rows[0], rows[1], rows[3], rows[2]], view);
    }

    [Fact]
    public void AChangeAfterAnotherSortUsesTheNewOrders()
    {
        // Arrange
        var rows = new ObservableCollection<Row>(Enumerable.Range(0, 4).Select(static x => new Row(x) { Name = x, Group = x }));
        using var view = CreateView(rows, true);
        view.SortBy("name");
        rows[0].Name = -1;
        view.RestoreSortOrders([new GridSortOrder("group")]);

        // Act
        rows[0].Name = 9;

        // Assert
        Assert.Equal(rows, view);
    }

    [Fact]
    public void AFilterWhoseReadRaisesANotificationIsApplied()
    {
        // Arrange
        var rows = CreateRows(0, 1, 2);
        using var view = CreateView(rows, true);
        var notified = false;

        // Act
        view.Filter = x =>
        {
            if (!notified)
            {
                notified = true;
                rows[2].Group = 1;
            }

            return x.Name > 0;
        };

        // Assert
        Assert.Equal([rows[1], rows[2]], view);
    }

    [Fact]
    public void AChangeKeepsTheRowsHandedOutBefore()
    {
        // Arrange
        var rows = CreateRows(0, 1, 2);
        using var view = CreateView(rows, true);
        view.SortBy("name");
        var items = view.Items;

        // Act
        rows[0].Name = 9;

        // Assert
        Assert.Equal([rows[0], rows[1], rows[2]], items);
        Assert.Equal([rows[1], rows[2], rows[0]], view.Items);
    }

    [Fact]
    public void SelectionFollowsAMovedRowAndIsLostWithAHiddenOne()
    {
        // Arrange
        var rows = CreateRows(0, 1, 2);
        using var view = CreateView(rows, true);
        view.SortBy("name");
        view.Filter = static x => x.Group >= 0;
        view.SetSelected(0, true);

        // Act
        rows[0].Name = 9;

        // Assert
        Assert.True(view.IsSelected(2));

        // Act
        rows[0].Group = -1;

        // Assert
        Assert.Equal(0, view.SelectedCount);
        Assert.Equal([rows[1], rows[2]], view);

        // Act
        rows[0].Name = 0;
        rows[0].Group = 0;

        // Assert
        Assert.Equal([rows[0], rows[1], rows[2]], view);
    }

    [Fact]
    public void TheSameHiddenRowInTwoPlacesMovesTogether()
    {
        // Arrange
        var rows = CreateRows(5, 1, 3);
        rows.Add(rows[0]);
        rows[0].Group = -1;
        using var view = CreateView(rows, false);
        view.SortBy("name");
        view.Filter = static x => x.Group >= 0;

        // Act
        rows[0].Name = 2;
        view.Filter = null;

        // Assert
        Assert.Equal([rows[1], rows[0], rows[0], rows[2]], view);
    }

    [Fact]
    public void RowsChangedByAHandlerAreAllShown()
    {
        // Arrange
        var rows = CreateRows(0, 1, 2, 3);
        using var view = CreateView(rows, true);
        view.SortBy("name");
        var handled = false;
        view.Changed += (_, _) =>
        {
            if (!handled)
            {
                handled = true;
                rows[1].Name = 8;
                rows[2].Name = 7;
            }
        };

        // Act
        rows[0].Name = 9;

        // Assert
        Assert.Equal([rows[3], rows[2], rows[1], rows[0]], view);
    }

    [Fact]
    public void ARowChangedByTheFilterIsShownToo()
    {
        // Arrange
        var rows = CreateRows(0, 1, 2);
        using var view = CreateView(rows, true);
        view.SortBy("name");
        var probe = new Probe();
        view.Filter = x =>
        {
            if (probe.Active && ReferenceEquals(x, rows[0]))
            {
                probe.Active = false;
                rows[1].Name = 9;
            }

            return true;
        };
        probe.Active = true;

        // Act
        rows[0].Name = 5;

        // Assert
        Assert.Equal([rows[2], rows[0], rows[1]], view);
    }

    [Fact]
    public void AFailingComparerReportsTheFailureAndKeepsTheRows()
    {
        // Arrange
        var rows = CreateRows(0, 1, 2);
        using var view = new GridDataView<Row>(rows, static x => x.Id);
        view.RegisterComparer("name", static (left, right, _) => (left.Name < 0) || (right.Name < 0) ? throw new NotSupportedException() : left.Name.CompareTo(right.Name));
        view.SortBy("name");
        var failures = new List<Exception>();
        var changes = 0;
        view.SortFailed += (_, e) => failures.Add(e.Error);
        view.Changed += (_, _) => changes++;

        // Act
        rows[2].Name = -1;

        // Assert
        Assert.IsType<NotSupportedException>(Assert.Single(failures).InnerException);
        Assert.Equal(0, changes);
        Assert.Equal([rows[0], rows[1], rows[2]], view);

        // Act
        rows[2].Name = 0;

        // Assert
        Assert.Equal([rows[0], rows[2], rows[1]], view);
    }

    [Fact]
    public void ASortCallbackPlacesTheChangedRow()
    {
        // Arrange
        var rows = CreateRows(0, 1, 2);
        using var view = CreateView(rows, true);
        view.SetSortCallback(["name"], static (items, _) => items.OrderByDescending(static x => x.Name));
        view.SortBy("name");

        // Act
        rows[0].Name = 9;

        // Assert
        Assert.Equal([rows[0], rows[2], rows[1]], view);
    }

    [Fact]
    public void AFilterThatChangesTheViewIsStillRefused()
    {
        // Arrange
        var rows = CreateRows(0, 1);
        using var view = CreateView(rows, true);
        var probe = new Probe();
        view.Filter = x =>
        {
            probe.Change?.Invoke();
            return x.Group >= 0;
        };
        view.SetSelected(1, true);
        probe.Change = view.ClearSelection;

        // Act
        void Change() => rows[0].Name = 5;

        // Assert
        Assert.Throws<InvalidOperationException>(Change);
        Assert.True(view.IsSelected(1));
    }

    [Fact]
    public void AChangedKeyIsStillRefused()
    {
        // Arrange
        var rows = CreateRows(0, 1);
        using var view = new GridDataView<Row>(rows, static x => x.Name);

        // Act
        void Change() => rows[0].Name = 5;

        // Assert
        Assert.Throws<InvalidOperationException>(Change);
    }

    private static ObservableCollection<Row> CreateRows(params int[] names) => [.. names.Select(static (x, i) => new Row(i) { Name = x })];

    private static GridDataView<Row> CreateView(IEnumerable<Row> rows, bool keyed)
    {
        var view = new GridDataView<Row>(rows, keyed ? static x => x.Id : null);
        view.RegisterSort("name", static x => x.Name);
        view.RegisterSort("group", static x => x.Group);
        return view;
    }

    private static GridSortOrder[] CreateOrders(int kind) => kind switch
    {
        0 => [],
        1 => [new("name")],
        2 => [new("group", true)],
        _ => [new("group"), new("name", true)]
    };

    private static List<Row> Sort(IEnumerable<Row> rows, IEnumerable<GridSortOrder> orders)
    {
        var sorted = rows.Order(Comparer<Row>.Create(static (_, _) => 0));
        foreach (var order in orders)
        {
            Func<Row, int> selector = order.Key == "name" ? static x => x.Name : static x => x.Group;
            sorted = order.Descending ? sorted.ThenByDescending(selector) : sorted.ThenBy(selector);
        }

        return [.. sorted];
    }

    private sealed class Probe
    {
        public int Read { get; set; }

        public int Compared { get; set; }

        public int Tested { get; set; }

        public bool Active { get; set; }

        public Action? Change { get; set; }
    }

    private sealed class Sequence(uint seed)
    {
        private uint state = seed;

        public int Next(int count)
        {
            state = unchecked((state * 1664525u) + 1013904223u);
            return (int)((state >> 8) % (uint)count);
        }
    }

    private sealed class QuietRow : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public int Name { get; set; }

        public void Notify() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
    }

    private sealed class Row(int id) : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public int Id { get; } = id;

        public int Name
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
            }
        }

        public int Group
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Group)));
            }
        }
    }
}
