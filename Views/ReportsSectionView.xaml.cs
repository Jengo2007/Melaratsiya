namespace Melaratsiya.Views;

public partial class ReportsSectionView : ContentView
{
    public event Func<Task>? ExportWaterRequested;
    public event Func<Task>? ExportDrainsRequested;
    public event Func<Task>? ExportJsonRequested;

    public ReportsSectionView()
    {
        InitializeComponent();
    }

    private async void OnExportWaterClicked(object? sender, EventArgs e)
    {
        if (ExportWaterRequested is not null)
            await ExportWaterRequested.Invoke();
    }

    private async void OnExportDrainsClicked(object? sender, EventArgs e)
    {
        if (ExportDrainsRequested is not null)
            await ExportDrainsRequested.Invoke();
    }

    private async void OnExportJsonClicked(object? sender, EventArgs e)
    {
        if (ExportJsonRequested is not null)
            await ExportJsonRequested.Invoke();
    }
}