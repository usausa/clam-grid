namespace Example.Modules.Grid;

using Example.Messaging;

public sealed class GridInventoryViewModel : AppViewModelBase
{
    private readonly InventoryDrawing drawing = new();

    public GridDataView<InventoryRow> Rows { get; }

    public GridController Grid { get; }

    //--------------------------------------------------------------------------------
    // Constructor
    //--------------------------------------------------------------------------------

    public GridInventoryViewModel()
    {
        Rows = new GridDataView<InventoryRow>(InventoryRow.CreateRows(), static x => x.Id);
        Disposables.Add(Rows);
        Rows.RegisterSort("name", static x => x.Name, StringComparer.CurrentCulture);
        Rows.RegisterSort("state", static x => x.State);
        Rows.RegisterSort("level", static x => x.Level);

        Grid = new GridController(CreateColumns());
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            drawing.Dispose();
        }

        base.Dispose(disposing);
    }

    //--------------------------------------------------------------------------------
    // Navigation
    //--------------------------------------------------------------------------------

    protected override Task OnNotifyBackAsync() => Navigator.ForwardAsync(ViewId.GridMenu);

    protected override Task OnNotifyFunction1() => OnNotifyBackAsync();

    //--------------------------------------------------------------------------------
    // Column
    //--------------------------------------------------------------------------------

    private GridColumn[] CreateColumns() =>
    [
        new("name", "品名", new GridValueAccessor<InventoryRow, string>(static x => x.Name)) { Width = GridColumnWidth.Star(), MinWidth = 115, LineCount = 2 },
        new("state", "在庫", new GridValueAccessor<InventoryRow, StockState>(static x => x.State)) { Width = GridColumnWidth.Absolute(60), Alignment = TextAlignment.Center, CellPainter = drawing.DrawState },
        new("level", "充足率", new GridValueAccessor<InventoryRow, double>(static x => x.Level)) { Width = GridColumnWidth.Absolute(70), CellPainter = drawing.DrawLevel },
        new("trend", "入出庫", new GridValueAccessor<InventoryRow, double[]>(static x => x.GetTrend())) { Width = GridColumnWidth.Absolute(90), AllowSorting = false, CellPainter = drawing.DrawTrend }
    ];
}
