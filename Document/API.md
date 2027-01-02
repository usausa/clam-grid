# ClamGrid API reference

## 📖 ClamGridView

### 🧩 Properties

| Name | Type | Default | Bindable | Description |
|---|---|---|:-:|---|
| `ItemsSource` | `IEnumerable?` | `null` | ✓ | Rows; an `IGridDataView` is used as is, other sources are wrapped in an owned `GridDataView<object>`. Each row must be an object of a reference type; `null` and a value type throw `ArgumentException`, and the same object can be used for more than one row |
| `DataView` | `IGridDataView?` | | | Data view that owns rows, selection and sort state |
| `ColumnDefinitions` | `GridColumnCollection` | | | All definitions including hidden columns, declared as XAML content |
| `ValueAccessors` | `IGridValueAccessorProvider?` | `null` | ✓ | Resolves the accessor of columns declared without one by `Key`, with `GetValueAccessor(key)`. The definitions are not changed, so the provider can be replaced and the definitions can be used in other grids. A key it does not know throws `InvalidOperationException` |
| `ColumnStates` | `IReadOnlyList<GridColumnState>` | `[]` | ✓ TwoWay | Visibility, order and saved width of all columns; a dragged width is saved here instead of the definition, the normalized value is written back and `null` restores the defaults including the declared widths |
| `FrozenColumnCount` | `int` | `0` | ✓ | Leading columns that stay in place while the others scroll; when they do not fit, only the leading columns whose total width is less than the body stay frozen and the value is kept. A negative value throws `ArgumentOutOfRangeException` |
| `SortOrders` | `IReadOnlyList<GridSortOrder>` | `[]` | ✓ TwoWay | Sort keys and directions; applied to the data view and written back after every sort, an empty list clears the sort and `null` leaves the view unchanged. A newly assigned data view takes over the current sort unless it already has one of its own |
| `SortCycle` | `GridSortCycle` | `AscendingDescending` | ✓ | Direction sequence of repeated header taps; the `None` variants remove the key on the third tap |
| `EmptyText` | `string?` | `null` | ✓ | Text drawn in the center of the body when there is no row; the headers stay, and `null` or an empty string draws nothing |
| `SelectionMode` | `GridSelectionMode` | `MultipleToggle` | ✓ | Selection behavior; a value set here is passed to every assigned data view, and the mode of the data view is shown when it is not set |
| `RowCount` | `int` | | | Number of rows |
| `SelectedCount` | `int` | | | Number of selected rows |
| `SelectedItems` | `IReadOnlyList<object>` | | | Selected rows in display order |
| `SelectedKeys` | `IReadOnlyList<object>` | `[]` | ✓ TwoWay | Keys of the selected rows in display order; applied to the data view and written back after every selection change, keys without a row are dropped, and `null` leaves the selection unchanged. The keys wait while `ItemsSource` is `null`, and a newly assigned data view takes over the current selection unless it already has one of its own |
| `IsReadOnly` | `bool` | `true` | ✓ | Default for boolean cell editing; `GridColumn.IsReadOnly` wins |
| `AllowColumnResizing` | `bool` | `true` | ✓ | Drag the header boundary to resize |
| `AllowColumnConfiguration` | `bool` | `true` | ✓ | Long press on a header requests the column configuration |
| `AllowRowDragging` | `bool` | `false` | ✓ | Drag the row header to reorder rows |
| `RowMover` | `IGridRowMover?` | `null` | ✓ | Applies row moves to the source collection |
| `CellTappedCommand` | `ICommand?` | `null` | ✓ | Runs after `CellTapped` with `GridCellEventArgs` |
| `CellLongPressedCommand` | `ICommand?` | `null` | ✓ | Runs after `CellLongPressed` with `GridCellEventArgs` |
| `SelectAllCommand` | `ICommand?` | `null` | ✓ | Replaces the bulk selection; the parameter is `bool` (select or clear) |
| `ColumnConfigurationCommand` | `ICommand?` | `null` | ✓ | Runs after `ColumnConfigurationRequested` with `GridColumnConfigurationEventArgs` |
| `CellValueChangedCommand` | `ICommand?` | `null` | ✓ | Runs after `CellValueChanged` with `GridCellValueEventArgs` |
| `ColumnWidthChangedCommand` | `ICommand?` | `null` | ✓ | Runs after `ColumnWidthChanged` with `GridColumnWidthEventArgs` |
| `RowMovedCommand` | `ICommand?` | `null` | ✓ | Runs after `RowMoved` with `GridRowMoveEventArgs` |
| `AutoMeasureRowLimit` | `int` | `32` | | Rows measured for `Auto` width columns, and read once in the other columns to find the fallback fonts of the automatic heights |
| `ScrollX`, `ScrollY` | `double` | | | Scroll offsets in DIP |
| `InputState` | `GridGestureState` | | | Current gesture state |
| `IsInertiaRunning` | `bool` | | | Inertial scrolling in progress |
| `BodyBounds` | `Rect` | | | Area of the cells in DIP, without the headers; `Rect.Zero` before the view has a size |

### 🛠 Methods

| Name | Returns | Description |
|---|---|---|
| `CreateColumnEditSession()` | `GridColumnEditSession` | Creates an editable copy of the column settings; `GridColumnEditSession.Create(columns, orders)` does the same without the view |
| `IsSelected(int rowIndex)` | `bool` | Whether the row is selected |
| `SetSelected(int rowIndex, bool value)` | `bool` | Selects or clears the row |
| `TryToggleSelection(int rowIndex, out bool isSelected)` | `bool` | Toggles the row selection |
| `TryToggleSelectionByKey(object key, out bool isSelected)` | `bool` | Toggles the selection by row key and scrolls the row into view without moving horizontally |
| `SelectAll()` | `void` | Selects all rows |
| `ClearSelection()` | `void` | Clears the selection |
| `SortByColumn(string columnKey)` | `GridSortResult` | Sorts by the column following `SortCycle`; rejected when the column is hidden or does not allow sorting |
| `Refresh()` | `void` | Rebuilds the rows from the source |
| `RefreshRows(int startIndex, int count)` | `bool` | Redraws values and colors of the rows |
| `ScrollTo(double x, double y)` | `void` | Scrolls to the offset |
| `ScrollIntoView(int rowIndex, string? columnKey = null, ScrollToPosition position = MakeVisible)` | `bool` | Places the row at `Start`, `Center` or `End`, or moves it just into view with `MakeVisible`; the column is revealed with the smallest move, and `null` or a hidden column keeps the horizontal offset |
| `ScrollIntoViewByKey(object key, ScrollToPosition position = MakeVisible)` | `bool` | Scrolls only vertically to the row with the key; `false` when no shown row has it |
| `HitTest(double x, double y)` | `GridHit` | Resolves the cell at the position in DIP; the result carries `ColumnKey` as well as the indexes |
| `GetCellBounds(int row, int column)`, `GetCellBounds(int row, string columnKey)` | `Rect?` | Cell in DIP, with the scroll applied and the frozen columns kept in place; `null` before the view has a size, for a row or column outside the range, and for a key that no shown column has |
| `GetColumnHeaderBounds(int column)`, `GetColumnHeaderBounds(string columnKey)` | `Rect?` | Column header in DIP, same `null` cases |
| `GetRowHeaderBounds(int row)` | `Rect?` | Row header in DIP, same `null` cases; the width is zero while `RowHeadersVisible` is `False` |
| `CancelInteraction()` | `void` | Stops the current gesture and inertia |
| `InvalidateSurface()` | `void` | Redraws the grid |
| `Dispose()` | `void` | Releases the data view subscriptions, timers and native resources |

Scroll requests made before the grid has a size are kept, the latest one is applied by the first layout and the `ScrollIntoView` methods return `true` for them.  
A row change from the data view other than a reset, or `RefreshRows`, keeps a pan and the inertia going; a tap, long press, column resize or row drag in progress is dropped.  
A press that stops the inertia is neither a tap nor a long press, and dragging from there scrolls again.  
While the grid is detached from the page, changes of the data view are not followed; the selection, sort and selection mode are written back when it is attached again.  

The grid is used on the UI thread; the members that change it throw `InvalidOperationException` when they are called from another thread, and a property keeps its previous value.  
After `Dispose()`, property changes are ignored and the methods that change the grid throw `ObjectDisposedException`.  

### 📣 Events

| Name | EventArgs | Description |
|---|---|---|
| `CellTapped` | `GridCellEventArgs` | Cell, header or corner tapped; `Handled` suppresses the command and the default action. Not raised for the cells of an `IsBoolean` column, where a tap only toggles the value when it is editable |
| `CellLongPressed` | `GridCellEventArgs` | Cell or header long pressed; not raised for the cells of an `IsBoolean` column |
| `CellValueChanging` | `GridCellValueEventArgs` | Boolean cell is about to change (cancelable) |
| `CellValueChanged` | `GridCellValueEventArgs` | Boolean cell changed |
| `SelectionChanged` | `EventArgs` | Selection changed |
| `SortRequested` | `GridSortRequestedEventArgs` | Sort is about to run (cancelable) |
| `SortChanged` | `EventArgs` | Sort orders changed |
| `SortFailed` | `GridSortFailedEventArgs` | Sort failed and the previous rows are kept |
| `ColumnWidthChanging` | `GridColumnWidthEventArgs` | Column resize is about to be applied (cancelable) |
| `ColumnWidthChanged` | `GridColumnWidthEventArgs` | Column width changed |
| `ColumnConfigurationRequested` | `GridColumnConfigurationEventArgs` | Column configuration requested by a long press on a header |
| `RowMoveRequested` | `GridRowMoveEventArgs` | Row drag is about to be applied (cancelable) |
| `RowMoved` | `GridRowMoveEventArgs` | Row moved |
| `FrameRendered` | `GridFrameEventArgs` | Render statistics of a frame |

## 📐 GridColumn

An `Element` whose properties are all bindable. A change is shown in every grid that uses the column, and the callbacks receive the column that the application defined.  
The column is not in the element tree, so it does not inherit a `BindingContext`: set the `Source` of the binding or the `BindingContext` of the column. For the same reason `DynamicResource` finds only the resources of the application, and a color set with `DynamicResource` or `AppThemeBinding` keeps its first value when the theme changes.  
In `ColumnDefinitions`, a `Key` changed to an empty one or to the key of another column throws `ArgumentException`, and one that `ValueAccessors` does not know throws `InvalidOperationException`; the previous key is kept.  
While the grid is detached from the page, changes of its columns are not followed or checked; they are shown when it is attached again, and a key that cannot be used throws there.  

| Name | Type | Default | Description |
|---|---|---|---|
| `Key` | `string` | `""` | Unique identifier used by `ColumnStates`, `ValueAccessors` and sorting |
| `Header` | `string` | `""` | Header text; line breaks (`&#10;` in XAML) split it into lines that are centered and truncated one by one; `null` throws `ArgumentNullException` |
| `ValueAccessor` | `IGridValueAccessor` | unresolved | Typed getter and optional setter: `GetValue(item)`, `SetValue(item, value)`, `CanWrite`, `ItemType` and `ValueType`; resolved by `Key` from `ValueAccessors` when omitted, and still unresolved in the definition afterwards; `null` throws `ArgumentNullException` |
| `Width` | `GridColumnWidth` | `Auto` | `Auto`, `Absolute(dip)` or `Star(weight)`; in XAML `Auto`, `85`, `*` or `2*` |
| `MinWidth` | `double` | `40` | Lower bound of the width for `Auto`, `Absolute` and `Star`, saved widths and resizing; a negative or non-finite value throws `ArgumentOutOfRangeException` |
| `Alignment` | `TextAlignment` | `Start` | Cell text alignment |
| `VerticalAlignment` | `TextAlignment` | `Center` | Vertical alignment of the cell text within the row height |
| `LineCount` | `int` | `1` | Cell text lines; above `1` the text is split at its line breaks (`&#10;` in XAML) into lines that are truncated one by one, lines past the count are dropped and `Auto` width measures the widest line. `0` draws as many lines as the row height allows without taking part in deriving it. At `1` the line breaks stay collapsed into spaces |
| `Format` | `string?` | `null` | Composite format applied to any value when it contains `{` (`{0:N0} pcs`, `{0} san`), otherwise a .NET format string applied to `IFormattable` values (`N0`, `D6`, `yyyy/MM/dd`); parsed when assigned, so an invalid composite format or one that refers to an argument other than `{0}` throws `FormatException` there |
| `Converter` | `IValueConverter?` | `null` | Runs on the cell value before `Format` when a text cell is painted; boolean cells, sorting and editing use the raw value |
| `HeaderBackground`, `HeaderTextColor`, `TextColor`, `Background` | `Color?` | `null` | Static colors; `null` falls back to the colors of the grid |
| `IsBoolean` | `bool` | `false` | Draws a check box and toggles the value on tap |
| `CellPainter` | `Action<SKCanvas, GridCellPaintContext>?` | `null` | Draws the content of the body cells instead of the text or the check box (see below) |
| `IsReadOnly` | `bool?` | `null` | Overrides `ClamGridView.IsReadOnly` for the column |
| `SortKey` | `string?` | `null` | Sort key registered on the data view when it differs from `Key` |
| `AllowSorting` | `bool` | `true` | A header tap sorts the column |
| `AllowResizing` | `bool` | `true` | The header boundary can be dragged |

### 🖌 CellPainter

The painter is called for every visible body cell of the column in every frame, after the background and before the grid lines.  
The canvas is in DIP and clipped to the cell, and its state is saved before the call and restored after it.  
`Format` and `Converter` are not applied, an `Auto` width comes from the header only, and taps, selection, sorting and the toggle of `IsBoolean` work as before.  
The painter runs while the grid is drawn, so it must not change the grid.  

| Name | Type | Description |
|---|---|---|
| `Bounds` | `SKRect` | Whole cell in DIP, also when part of it is hidden by the frozen columns or the edges |
| `Item` | `object` | Row item |
| `RowIndex`, `ColumnIndex` | `int` | Indexes in the current display order |
| `Column` | `GridColumn` | Column being painted |
| `Value` | `object?` | Raw value of the `ValueAccessor` |
| `IsSelected` | `bool` | Whether the row is selected |
| `Colors` | `GridColors` | Text and background colors with the selection and `CellColors` applied |

The application draws into the cell with SkiaSharp; the grid only clips the canvas to the cell and calls back.  

```csharp
new GridColumn("trend", "Trend", new GridValueAccessor<SalesRow, double[]>(static x => x.GetSales()))
{
    Width = GridColumnWidth.Absolute(140),
    CellPainter = static (canvas, context) =>
    {
        if (context.Value is double[] { Length: > 1 } values)
        {
            using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = SKColors.DodgerBlue };
            var bounds = SKRect.Inflate(context.Bounds, -8, -6);
            var minimum = values.Min();
            var range = Math.Max(values.Max() - minimum, Double.Epsilon);
            var points = new SKPoint[values.Length];
            for (var i = 0; i < values.Length; i++)
            {
                var x = bounds.Left + (bounds.Width * i / (values.Length - 1));
                points[i] = new SKPoint(x, (float)(bounds.Bottom - (bounds.Height * (values[i] - minimum) / range)));
            }

            canvas.DrawPoints(SKPointMode.Polygon, points, paint);
        }
    }
}
```

The example keeps the paints in a field and reuses the point buffer (`Example/Modules/Grid/SparklineDrawing.cs`), so a painted cell whose value is a reference type such as `double[]` allocates nothing per frame, apart from the `SKPath` of the area sparkline.  
A value type is boxed for `CellPainter` and `CellColors` in every frame.  

## 🧭 GridColumnState

An entry of `ColumnStates`, also produced by `GridColumnEditSession.Export()`.  

| Name | Type | Description |
|---|---|---|
| `Key` | `string` | Column key |
| `IsVisible` | `bool` | Whether the column is shown |
| `Width` | `double?` | Absolute width in DIP saved by a drag on the header boundary, kept while the column is hidden; `null` uses the width of the definition and `GridColumnOption.Width` edits it in a settings screen |

A `null` in `ColumnStates`, `SortOrders` or `SelectedKeys` throws `ArgumentNullException`. A value refused with an exception is not stored, and the property can be set again.  
Changing `ColumnDefinitions` or `ColumnStates` is folded into one arrangement, which runs when the grid is drawn or when `ColumnStates` is read. The visible columns in display order are `ColumnStates` where `IsVisible`, and their effective width is `Width` of the state or the declared width of the definition when it is `null`.  
Changing a property of a definition, `column.Width = …`, is folded into the same arrangement; a change of the colors, `Alignment`, `VerticalAlignment`, `IsReadOnly` or `AllowResizing` only redraws the grid. Both cancel the gesture in progress like a change of `ColumnDefinitions`.  

## 🎨 Appearance

The look is set with ordinary bindable properties on the view; there is no style object.  
The grid builds a snapshot of them when one changes, so a frame reads one object and allocates nothing.  
Each size is validated when it is assigned: the font size, the heights, the scroll bar thickness and the grid line width must be positive, the paddings and the row header width zero or more; otherwise `ArgumentOutOfRangeException` is thrown.  
The colors and texts whose type has no `?` throw `ArgumentNullException` for `null`.  
The default colors follow the Material palette: Blue 700 header, Cyan 700 and Orange 700 for the sorted column, Blue 100 selection and Gray tints.  

| Name | Type | Default | Description |
|---|---|---|---|
| `FontFamily` | `string` | `monospace` | Primary font; missing characters are resolved through `FallbackFonts` of SkiaExtension |
| `FontSize` | `double` | `16` | Font size in DIP |
| `HorizontalPadding`, `VerticalPadding` | `double` | `8` | Cell padding in DIP |
| `RowHeight`, `HeaderHeight` | `double?` | `null` | `null` derives the height from the primary font and the fallback fonts resolved while measuring; the rows also count the largest `GridColumn.LineCount` and the header the most lines among all column headers and the corner text, hidden definitions included, so showing or hiding columns keeps both heights |
| `RowHeaderWidth` | `double` | `48` | Width of the row header |
| `ColumnHeadersVisible`, `RowHeadersVisible` | `bool` | `true` | Visibility of the headers |
| `HorizontalLinesVisible`, `VerticalLinesVisible` | `bool` | `true` | Lines of the body, the headers and the corner; `False` for both draws no grid lines |
| `GridLineWidth` | `double` | `0.5` | Width of the grid lines in DIP |
| `ScrollBarVisible`, `ScrollBarThickness`, `ScrollBarColor` | `bool`, `double`, `Color` | `true`, `4`, `#8C64748B` | Scroll bars drawn over the right and bottom edges while the content overflows; the corner radius is half the thickness and the bar keeps a gap of one DIP from the edge |
| `CornerText` | `string` | `#` | Text of the corner cell above the row headers; line breaks work as in column headers |
| `RowHeaderAlignment` | `TextAlignment` | `End` | Alignment of the row header text |
| `BackgroundColor` | `Color?` | `null` | Background of the whole grid and the fallback of every cell; `null` fills it with white. This is the ordinary MAUI property of the view |
| `TextColor`, `HeaderBackground`, `HeaderTextColor`, `RowHeaderBackground`, `GridLineColor`, `SelectedBackground`, `SelectedTextColor` | `Color` | | Base colors |
| `AlternatingRowBackground` | `Color?` | `null` | Background of every second row in display order; the selection, `RowBackground` and the column background win, row headers keep their own color |
| `FrozenLineColor` | `Color` | `#9E9E9E` | Separator on the right edge of the frozen columns |
| `EmptyTextColor` | `Color` | `#9E9E9E` | Color of `ClamGridView.EmptyText` |
| `AscendingHeaderBackground`, `DescendingHeaderBackground` | `Color` | | Header background of the primary sort key |
| `AscendingSortMark`, `DescendingSortMark` | `string` | `↑`, `↓` | Text drawn next to the header of a sorted column; kept when the header text is truncated |
| `SortMarkPosition` | `GridSortMarkPosition` | `Start` | `Start` draws the mark before the header text, `End` after it |
| `SortPriorityVisible` | `bool` | `false` | With several sort keys, marks the secondary keys too and appends the priority (`▲2`) |
| `RowBackground` | `Func<object, Color?>?` | `null` | Row background by item |
| `RowHeaderText` | `Func<GridRowHeaderTextContext, string?>?` | `null` | Row header text by item and selection state; `null` falls back to the row number |
| `CellColors`, `ColumnHeaderColors`, `RowHeaderColors` | callback | `null` | Per cell and per header colors with the item, column, sort state and default colors in the context |

### Callback contexts

`CellColors`, `ColumnHeaderColors` and `RowHeaderColors` return a `GridColors`, where a `null` color keeps the one of `DefaultColors`.  
The indexes follow the current display order, and `DefaultColors` already includes the selection and sort colors.  

| Type | Members |
|---|---|
| `GridColors` | `TextColor`, `Background` (`Color?`) |
| `GridCellColorContext` | `Item`, `RowIndex`, `Column`, `ColumnIndex`, `Value`, `IsSelected`, `DefaultColors` |
| `GridColumnHeaderColorContext` | `Column`, `ColumnIndex`, `SortOrder` (`null` when not sorted), `SortPriority` (`0` for the primary key, `-1` when not sorted), `DefaultColors` |
| `GridRowHeaderColorContext` | `Item`, `RowIndex`, `IsSelected`, `DefaultColors` |
| `GridRowHeaderTextContext` | `Item`, `RowIndex`, `IsSelected` |

### ClamGridThemes

The library ships a `ResourceDictionary` whose keyed style carries both themes with `{AppThemeBinding}`, so merging it once is enough.  

| Key | Target | Description |
|---|---|---|
| `ClamGridTheme` | `ClamGridView` | The thirteen colors of both themes; the sizes and the visibility are left to the application |

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <clam:ClamGridThemes />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>

<Style TargetType="clam:ClamGridView" BasedOn="{StaticResource ClamGridTheme}" />
```

⚠️ MAUI picks the most specific implicit style and does not merge two of them, so base an application style on the key instead of writing a second implicit style for the same type.

## 🗂 GridDataView&lt;T&gt;

| Member | Description |
|---|---|
| `GridDataView(IEnumerable source, Func<T, object?>? keySelector)` | Wraps the rows; a `null` row, and a key that is `null` or used twice, throw `ArgumentException`, and without `keySelector` the row itself is the key. Without it the same object can be used for more than one row; the key of the second and later ones is an internal object that identifies the row by its number among them. The selection follows the key, so it survives sorting, refreshes and a reload of the rows, and `INotifyCollectionChanged` / `INotifyPropertyChanged` sources are tracked |
| `Count`, `this[int]`, `SourceCount`, `SelectedCount`, `SelectedItems`, `SelectedKeys`, `SortOrders`, `SelectionMode` | State for binding and logic; `Count` and the indexes cover the rows the filter keeps, `SourceCount` all rows |
| `Filter` | `Func<T, bool>?` that hides the rows it rejects; it runs again for every row on source changes and for the changed row on row changes, hidden rows lose their selection, and it survives `SetSource` like the sort. Setting it does not sort again, so it is applied even while the sort fails. Hidden rows keep their place in the sort, so sort callbacks receive them as well |
| `SetSelected`, `TryToggleSelection`, `SetSelectedKeys(keys)`, `SelectAll`, `ClearSelection`, `UpdateSelection(predicate)` | Selection API; `SetSelectedKeys` replaces the selection with the rows of the given keys, drops the keys without a row, and returns `false` without applying anything while a notification is running |
| `RegisterSort(key, selector, comparer)`, `RegisterComparer(key, comparison)`, `SetSortCallback(keys, callback)` | Sort key registration; the callback variant delegates the sorting itself, for example to a database query |
| `SortBy(key, cycle)`, `RestoreSortOrders(orders)` | Sort by a key following a `GridSortCycle` (ascending then descending when omitted) and restore a saved sort state |
| `SetSource(rows)`, `Refresh()`, `Suspend()` / `Resume()` | Replace the rows, rebuild them or batch changes; the selection keeps every row whose key is still there, so reloading the rows as new instances of the same keys keeps it. When `SetSource` throws because the rows or the filter fail, the previous rows stay in use |
| `Items`, `GetRowKey(rowIndex)`, `IndexOfKey(key)`, `IsSelected(rowIndex)`, `CanSort(key)` | Rows in display order and lookups; `IndexOfKey` returns `-1` for a key without a shown row |
| `RowKeyComparer`, `Version`, `ResetVersion` | Comparer of the row keys, a number that grows with every change of the rows, and its value at the last reset |
| `ClearSortCallback()`, `CancelPendingSort()` | Return to the registered comparers, and drop the sort that is running |
| `Changed` | `GridDataChangedEventArgs` for every change of the rows, the order or the selection |
| `SelectionChanged`, `SortRequested`, `SortChanged`, `SortFailed` | Events with the same meaning as on the view |
| `PropertyChanged`, `CollectionChanged` | Notifications for bindings; `CollectionChanged` is always a `Reset` |

The data view belongs to the thread that created it, and that is where the bound collection has to be changed as well; the members that change it throw `InvalidOperationException` when they are called from another thread and `ObjectDisposedException` after `Dispose()`.  
A change made from inside one of its own events is refused as well: most members throw `InvalidOperationException`, while `SetSelectedKeys` returns `false` and `RestoreSortOrders` returns a `Rejected` result. Defer it until the notification returns.  

`SetSortCallback` takes a `GridSortCallback<T>`, `(rows, orders) => sorted rows`: it receives a copy of the rows and the sort orders with the primary key first, and returns every row exactly once.  

`GridRowMover<T>(source, view)` is the `IGridRowMover` for an `ObservableCollection<T>`: `CanMove` is `true` while the rows are neither sorted nor filtered, and `Move(rowKey, targetIndex)` moves the row in the collection.  

### GridSortResult

The result of `SortBy`, `SortByColumn` and `RestoreSortOrders`, which takes `GridSortOrder(key, descending)` entries with `Key` and `Descending`.  

| Name | Type | Description |
|---|---|---|
| `Status` | `GridSortStatus` | Outcome of the sort |
| `IgnoredKeys` | `IReadOnlyList<string>` | Keys that are not registered and were left out |
| `Error` | `Exception?` | Error of a `Failed` sort |

## 📣 Event arguments

`Cancel` stops the operation, and `Handled` skips the command and the default action.  

| Type | Members |
|---|---|
| `GridCellEventArgs` | `Hit`, `Position` in DIP, `Item` (`null` for a column header and the corner), `ColumnKey` (`null` for a row header and the corner), `Handled` |
| `GridCellValueEventArgs` | `Hit`, `Item`, `ColumnKey`, `OldValue`, `NewValue`, `Cancel` |
| `GridSortRequestedEventArgs` | `Orders`, `Cancel` |
| `GridSortFailedEventArgs` | `Error` |
| `GridColumnWidthEventArgs` | `ColumnKey`, `ColumnIndex`, `OldWidth` and `NewWidth` in DIP, `Cancel` |
| `GridColumnConfigurationEventArgs` | `Columns`, `Orders`, `ColumnKey` of the pressed header, `CreateEditSession()`, `Handled` |
| `GridRowMoveEventArgs` | `RowKey`, `OldIndex`, `NewIndex`, `Cancel` |
| `GridFrameEventArgs` | `Milliseconds`, `RenderedCells`, `TextMeasurements`, `Rows` and `Columns` in view, `FrozenColumns`, `ScrollX`, `ScrollY` |
| `GridDataChangedEventArgs` | `Kind`, `OrderChanged`, `SelectionChanged` |

`GridHit` has `CellType`, `RowIndex`, `ColumnIndex` and `ColumnKey`; an index is `-1` where there is no row or column.  
`GridIndexRange` has `Start`, `End` (exclusive) and `Count`.  

## 🧭 Enumerations

| Type | Value | Description |
|---|---|---|
| `GridSelectionMode` | `None` | No selection |
| | `SingleToggle` | Up to one row |
| | `MultipleToggle` | Any number of rows |
| `GridSortCycle` | `AscendingDescending`, `DescendingAscending` | Switches between the two directions |
| | `AscendingDescendingNone`, `DescendingAscendingNone` | Removes the key after the second direction |
| `GridSortStatus` | `Applied` | The rows are sorted |
| | `Canceled` | `SortRequested` canceled it |
| | `Rejected` | The key cannot be sorted, or a sort or a notification is running |
| | `Superseded` | The rows changed or `CancelPendingSort()` was called while it ran |
| | `Failed` | An error occurred and the previous rows are kept |
| `GridSortMarkPosition` | `Start`, `End` | Place of the sort mark beside the header text |
| `GridCellType` | `None`, `Cell`, `ColumnHeader`, `RowHeader`, `CornerHeader` | Part of the grid at a position |
| `GridColumnWidthUnit` | `Auto`, `Absolute`, `Star` | `Unit` of a `GridColumnWidth` |
| `GridGestureState` | `Idle`, `Pressed`, `Panning`, `LongPressed`, `Resizing`, `RowDragging` | Gesture in progress |
| | `Blocked` | Ignores the fingers until all of them are lifted |
| `GridDataChangeKind` | `Reset`, `Refresh` | All rows read again |
| | `Add`, `Remove`, `Move`, `Replace` | Change of the source collection |
| | `Item` | Property of a row |
| | `Sort`, `Selection`, `Filter` | Sort order, selection or selection mode, and filter |

## 🔤 Fonts

Per character font fallback comes from [SkiaExtension](https://github.com/usausa/skia-extension).  
Configure it with `FallbackFonts` in the `SkiaExtension` namespace at startup, before the first grid is shown.  
`Languages` defaults to the UI language of the device.  
The `Typefaces` also count toward the automatic row height.  

```csharp
FallbackFonts.Languages = ["ja", "en"];
FallbackFonts.Typefaces = [SKTypeface.FromStream(await FileSystem.OpenAppPackageFileAsync("NotoSansJP-Regular.ttf"))];
```
