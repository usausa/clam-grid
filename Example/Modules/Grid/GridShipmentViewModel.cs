namespace Example.Modules.Grid;

using Example.Messaging;

public sealed partial class GridShipmentViewModel : AppViewModelBase
{
    private static readonly Color NormalBackground = Color.FromArgb("#F4F7FB");

    private static readonly Color ChilledBackground = Color.FromArgb("#EAF6FC");

    private static readonly Color UrgentBackground = Color.FromArgb("#FFF0E4");

    private readonly ShipmentDrawing drawing = new();

    public GridDataView<ShipmentRow> Rows { get; }

    public GridController Grid { get; }

    [ObservableProperty]
    public partial IReadOnlyList<GridSortOrder> SortOrders { get; set; } = [new("departure"), new("kind")];

    public Func<object, Color?> RowBackground { get; } = SelectBackground;

    //--------------------------------------------------------------------------------
    // Constructor
    //--------------------------------------------------------------------------------

    public GridShipmentViewModel()
    {
        Rows = new GridDataView<ShipmentRow>(ShipmentRow.CreateRows(), static x => x.Id);
        Disposables.Add(Rows);
        Rows.RegisterSort("departure", static x => x.Departure);
        Rows.RegisterSort("kind", static x => x.Kind);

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
        new("destination", "配送先", new GridValueAccessor<ShipmentRow, string>(static x => x.Destination)) { Width = GridColumnWidth.Star(), MinWidth = 120, LineCount = 2, AllowSorting = false },
        new("kind", "便種", new GridValueAccessor<ShipmentRow, string>(static x => FormatKind(x.Kind))) { Width = GridColumnWidth.Absolute(60), Alignment = TextAlignment.Center },
        new("departure", "出荷", new GridValueAccessor<ShipmentRow, TimeOnly>(static x => x.Departure)) { Width = GridColumnWidth.Absolute(62), Alignment = TextAlignment.Center, Format = "HH:mm" },
        new("inspected", "検品", new GridValueAccessor<ShipmentRow, bool>(static x => x.Inspected, static (x, v) => x.Inspected = v)) { Width = GridColumnWidth.Absolute(44), MinWidth = 24, AllowSorting = false, IsBoolean = true },
        new("stage", "配送工程", new GridValueAccessor<ShipmentRow, int>(static x => x.Stage)) { Width = GridColumnWidth.Absolute(98), AllowSorting = false, CellPainter = drawing.DrawStage }
    ];

    private static string FormatKind(ShipmentKind kind) => kind switch
    {
        ShipmentKind.Normal => "通常",
        ShipmentKind.Chilled => "冷蔵",
        _ => "至急"
    };

    private static Color SelectBackground(object item) => ((ShipmentRow)item).Kind switch
    {
        ShipmentKind.Normal => NormalBackground,
        ShipmentKind.Chilled => ChilledBackground,
        _ => UrgentBackground
    };
}
