using System.Globalization;
using System.Text;
using System.Text.Json;
using Melaratsiya.Models;
using Melaratsiya.Services;

namespace Melaratsiya.Views;

public partial class HomePage : ContentPage
{
    private readonly DatabaseService _db = new();

    private List<WaterMeasurement> _waters = new();
    private List<DrainRecord> _drains = new();
    private List<CropInfo> _crops = new();

    private bool? _lastWideState;
    private bool _isLoaded;

    public HomePage()
    {
        InitializeComponent();

        WaterView.RecordAdded += async item =>
        {
            try
            {
                double.TryParse(item.Depth.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double depth);
                double? salinity = double.TryParse(item.Salinity.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double sal)
                    ? sal
                    : null;

                string note = string.IsNullOrWhiteSpace(item.Crop)
                    ? item.Note
                    : (string.IsNullOrWhiteSpace(item.Note) ? $"Зироат: {item.Crop}" : $"Зироат: {item.Crop}. {item.Note}");

                var entity = new WaterMeasurement
                {
                    Well = item.Well,
                    Date = DateTime.TryParse(item.Date, out var dt) ? dt : DateTime.Now,
                    Depth = depth,
                    District = item.District,
                    Salinity = salinity,
                    Note = note,
                    Latitude = item.Latitude,
                    Longitude = item.Longitude
                };

                await _db.SaveMeasurementAsync(entity);
                await ReloadFromDbAsync();
                await DisplayAlertAsync("Тайёр", "Ченкунӣ ба база сабт шуд!", "Хуб");
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Хатогӣ", ex.Message, "Хуб");
            }
        };

        WaterView.DeleteRequested += async item =>
        {
            try
            {
                var entity = _waters.FirstOrDefault(w => w.Id == item.Id);
                if (entity is null)
                    return;

                bool confirm = await DisplayAlertAsync("Тасдиқ", $"Ченкунии «{entity.Well}» нест карда шавад?", "Ҳа", "Не");
                if (!confirm)
                    return;

                await _db.DeleteMeasurementAsync(entity);
                await ReloadFromDbAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Хатогӣ", ex.Message, "Хуб");
            }
        };

        DrainsView.RecordAdded += async item =>
        {
            try
            {
                double.TryParse(item.Length.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double length);
                double? depth = double.TryParse(item.Depth.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double d)
                    ? d
                    : null;

                var entity = new DrainRecord
                {
                    Name = item.Name,
                    Type = item.Type,
                    Length = length,
                    Depth = depth,
                    Condition = item.Condition,
                    Location = item.Location,
                    Latitude = item.Latitude,
                    Longitude = item.Longitude
                };

                await _db.SaveDrainAsync(entity);
                await ReloadFromDbAsync();
                await DisplayAlertAsync("Тайёр", "Заҳкаш ба база сабт шуд!", "Хуб");
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Хатогӣ", ex.Message, "Хуб");
            }
        };

        DrainsView.DeleteRequested += async item =>
        {
            try
            {
                var entity = _drains.FirstOrDefault(d => d.Id == item.Id);
                if (entity is null)
                    return;

                bool confirm = await DisplayAlertAsync("Тасдиқ", $"Заҳкаши «{entity.Name}» нест карда шавад?", "Ҳа", "Не");
                if (!confirm)
                    return;

                await _db.DeleteDrainAsync(entity);
                await ReloadFromDbAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Хатогӣ", ex.Message, "Хуб");
            }
        };

        CropsView.RecordAdded += async item =>
        {
            try
            {
                double.TryParse(item.SafeDepth.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double minDepth);

                var entity = new CropInfo
                {
                    Name = item.Name,
                    ImageName = item.ImagePath,
                    MinWaterDepth = minDepth,
                    Description = string.IsNullOrWhiteSpace(item.Area) || item.Area == "—"
                        ? $"Ҳолат: {item.Status}"
                        : $"Масоҳат: {item.Area} га · Ҳолат: {item.Status}"
                };

                await _db.SaveCropAsync(entity);
                await ReloadFromDbAsync();
                await DisplayAlertAsync("Тайёр", "Зироат ба база сабт шуд!", "Хуб");
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Хатогӣ", ex.Message, "Хуб");
            }
        };

        CropsView.DeleteRequested += async item =>
        {
            try
            {
                var entity = _crops.FirstOrDefault(c => c.Id == item.Id);
                if (entity is null)
                    return;

                bool confirm = await DisplayAlertAsync("Тасдиқ", $"Зироати «{entity.Name}» нест карда шавад?", "Ҳа", "Не");
                if (!confirm)
                    return;

                await _db.DeleteCropAsync(entity);
                await ReloadFromDbAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Хатогӣ", ex.Message, "Хуб");
            }
        };

        ReportsView.ExportWaterRequested += ExportWaterCsvAsync;
        ReportsView.ExportDrainsRequested += ExportDrainsCsvAsync;
        ReportsView.ExportJsonRequested += ExportJsonAsync;

        ShowSection("home");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_isLoaded)
            return;

        _isLoaded = true;
        await LoadInitialDataAsync();
    }

    private async Task LoadInitialDataAsync()
    {
        try
        {
            await _db.SeedDemoDataAsync();
            await ReloadFromDbAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Хатогии база", $"Маълумот бор нашуд: {ex.Message}", "Хуб");
        }
    }

    private async Task ReloadFromDbAsync()
    {
        _waters = await _db.GetMeasurementsAsync();
        _drains = await _db.GetDrainsAsync();
        _crops = await _db.GetCropsAsync();

        RefreshAll();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width <= 0)
            return;

        bool isWide = width >= 720;
        if (_lastWideState == isWide)
            return;

        _lastWideState = isWide;
        ApplyResponsiveLayout(isWide, width);
    }

    private void ApplyResponsiveLayout(bool isWide, double currentWidth)
    {
        AppContainer.WidthRequest = Math.Min(currentWidth, 1180);
        TopNavScroll.IsVisible = isWide;
        BottomNavBar.IsVisible = !isWide;

        StatsGrid.ColumnDefinitions.Clear();
        StatsGrid.RowDefinitions.Clear();

        if (isWide)
        {
            StatsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            StatsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            StatsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            StatsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            StatsGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            Grid.SetRow(StatCard1, 0); Grid.SetColumn(StatCard1, 0);
            Grid.SetRow(StatCard2, 0); Grid.SetColumn(StatCard2, 1);
            Grid.SetRow(StatCard3, 0); Grid.SetColumn(StatCard3, 2);
            Grid.SetRow(StatCard4, 0); Grid.SetColumn(StatCard4, 3);
        }
        else
        {
            StatsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            StatsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            StatsGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            StatsGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            Grid.SetRow(StatCard1, 0); Grid.SetColumn(StatCard1, 0);
            Grid.SetRow(StatCard2, 0); Grid.SetColumn(StatCard2, 1);
            Grid.SetRow(StatCard3, 1); Grid.SetColumn(StatCard3, 0);
            Grid.SetRow(StatCard4, 1); Grid.SetColumn(StatCard4, 1);
        }

        MiddleGrid.ColumnDefinitions.Clear();
        MiddleGrid.RowDefinitions.Clear();

        if (isWide)
        {
            MiddleGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(2, GridUnitType.Star)));
            MiddleGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
            MiddleGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            Grid.SetRow(RecentCard, 0); Grid.SetColumn(RecentCard, 0);
            Grid.SetRow(QuickActionsCard, 0); Grid.SetColumn(QuickActionsCard, 1);
        }
        else
        {
            MiddleGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            MiddleGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            MiddleGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            Grid.SetRow(RecentCard, 0); Grid.SetColumn(RecentCard, 0);
            Grid.SetRow(QuickActionsCard, 1); Grid.SetColumn(QuickActionsCard, 0);
        }

        WaterView.ApplyResponsive(isWide);
        DrainsView.ApplyResponsive(isWide);
        CropsView.ApplyResponsive(isWide);
    }

    private void ShowSection(string section)
    {
        SectionHome.IsVisible = section == "home";
        WaterView.IsVisible = section == "water";
        DrainsView.IsVisible = section == "drains";
        CropsView.IsVisible = section == "crops";
        ReportsView.IsVisible = section == "reports";

        string[] keys = { "Home", "Water", "Drains", "Crops", "Reports" };
        string[] ids = { "home", "water", "drains", "crops", "reports" };

        for (int i = 0; i < keys.Length; i++)
        {
            bool isActive = ids[i] == section;
            if (this.FindByName<Border>($"TopTab{keys[i]}") is { } topBorder)
                topBorder.BackgroundColor = isActive ? Colors.White : Colors.Transparent;

            if (this.FindByName<Label>($"TopLbl{keys[i]}") is { } topLabel)
                topLabel.TextColor = isActive ? Color.FromArgb("#174b3b") : Color.FromArgb("#607168");

            if (this.FindByName<Label>($"BotIcon{keys[i]}") is { } botIcon)
                botIcon.TextColor = isActive ? Color.FromArgb("#174b3b") : Color.FromArgb("#78867e");

            if (this.FindByName<Label>($"BotLbl{keys[i]}") is { } botLabel)
            {
                botLabel.TextColor = isActive ? Color.FromArgb("#174b3b") : Color.FromArgb("#78867e");
                botLabel.FontAttributes = isActive ? FontAttributes.Bold : FontAttributes.None;
            }
        }

        _ = MainScrollView.ScrollToAsync(0, 0, false);
    }

    private void OnTabHomeTapped(object? sender, EventArgs e) => ShowSection("home");
    private void OnTabWaterTapped(object? sender, EventArgs e) => ShowSection("water");
    private void OnTabDrainsTapped(object? sender, EventArgs e) => ShowSection("drains");
    private void OnTabCropsTapped(object? sender, EventArgs e) => ShowSection("crops");
    private void OnTabReportsTapped(object? sender, EventArgs e) => ShowSection("reports");

    private void RefreshAll()
    {
        WaterCountLabel.Text = _waters.Count.ToString();
        DrainsCountLabel.Text = _drains.Count.ToString();
        CropsCountLabel.Text = _crops.Count.ToString();

        WaterView.SetCrops(_crops.Select(c => c.Name));

        var waterItems = _waters.Select(w => new WaterSectionView.WaterItem(
            w.Id,
            w.Date.ToString("yyyy-MM-dd"),
            w.Well,
            w.Depth.ToString("0.##", CultureInfo.InvariantCulture),
            w.District,
            w.Salinity?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty,
            ExtractCropFromNote(w.Note),
            w.Note,
            w.Latitude,
            w.Longitude
        ));

        var drainItems = _drains.Select(d => new DrainsSectionView.DrainItem(
            d.Id,
            d.Name,
            d.Type,
            d.Length.ToString("0.##", CultureInfo.InvariantCulture),
            d.Depth?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty,
            d.Condition,
            d.Location,
            d.Latitude,
            d.Longitude
        ));

        var cropItems = _crops.Select(c => new CropsSectionView.CropItem(
            c.Id,
            c.Name,
            "—",
            c.MinWaterDepth > 0 ? c.MinWaterDepth.ToString("0.##", CultureInfo.InvariantCulture) : "—",
            string.IsNullOrWhiteSpace(c.Description) ? "Хуб" : c.Description,
            c.ImageName
        ));

        WaterView.RenderRows(waterItems);
        DrainsView.RenderRows(drainItems);
        CropsView.RenderRows(cropItems);
    }

    private static string ExtractCropFromNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
            return string.Empty;

        const string prefix = "Зироат: ";
        if (!note.StartsWith(prefix, StringComparison.Ordinal))
            return string.Empty;

        string rest = note[prefix.Length..];
        int dotIndex = rest.IndexOf(". ", StringComparison.Ordinal);
        return dotIndex >= 0 ? rest[..dotIndex] : rest;
    }

    private async Task ExportWaterCsvAsync()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Сана;Чоҳ;Чуқурӣ;Ноҳия;EC;Арз (Lat);Тӯл (Lon);Эзоҳ");
        foreach (var w in _waters)
            sb.AppendLine($"{w.Date:yyyy-MM-dd};{w.Well};{w.Depth};{w.District};{w.Salinity};{w.Latitude};{w.Longitude};{w.Note}");
        await SaveFileAsync("water.csv", sb.ToString());
    }

    private async Task ExportDrainsCsvAsync()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Ном;Навъ;Дарозӣ;Умқ;Ҳолат;Ҷойгиршавӣ;Арз (Lat);Тӯл (Lon)");
        foreach (var d in _drains)
            sb.AppendLine($"{d.Name};{d.Type};{d.Length};{d.Depth};{d.Condition};{d.Location};{d.Latitude};{d.Longitude}");
        await SaveFileAsync("drains.csv", sb.ToString());
    }

    private async Task ExportJsonAsync()
    {
        var json = JsonSerializer.Serialize(new
        {
            waters = _waters,
            drains = _drains,
            crops = _crops,
            createdAt = DateTime.UtcNow
        }, new JsonSerializerOptions { WriteIndented = true });

        await SaveFileAsync("soilmonitoring-backup.json", json);
    }

    private async Task SaveFileAsync(string fileName, string content)
    {
        string path = Path.Combine(FileSystem.CacheDirectory, fileName);
        await File.WriteAllTextAsync(path, content, new UTF8Encoding(true));
        await DisplayAlertAsync("Содирот", $"Файл омода шуд:\n{path}", "Хуб");
    }
}