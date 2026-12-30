using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Maui.Controls.Shapes;
using Melaratsiya.Models;
using Melaratsiya.Services;
using IOPath = System.IO.Path;
using ShapesPath = Microsoft.Maui.Controls.Shapes.Path;

namespace Melaratsiya.Views;

public partial class HomePage : ContentPage
{
    private record CategoryModalRow(
        int RecordId,
        string Kind,
        string Icon,
        string Title,
        string District,
        string Badge,
        IReadOnlyList<string> Chips,
        string? CoordinatesText,
        double? Latitude,
        double? Longitude,
        string DetailsText,
        bool IsWarning = false);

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

                var saved = _waters.OrderByDescending(x => x.Id).FirstOrDefault() ?? entity;
                WaterView.RenderRows([ToWaterItem(saved)]);

                await ShowAlertAsync("Тайёр", "Ченкунӣ ба база сабт шуд!", "Хуб");
            }
            catch (Exception ex)
            {
                await ShowAlertAsync("Хатогӣ", ex.Message, "Хуб");
            }
        };

        WaterView.DeleteRequested += async item =>
        {
            try
            {
                var entity = _waters.FirstOrDefault(w => w.Id == item.Id);
                if (entity is null)
                    return;

                bool confirm = await ShowConfirmAsync("Тасдиқ", $"Ченкунии «{entity.Well}» нест карда шавад?", "Ҳа", "Не");
                if (!confirm)
                    return;

                await _db.DeleteMeasurementAsync(entity);
                await ReloadFromDbAsync();
                WaterView.ClearSessionPreview();
            }
            catch (Exception ex)
            {
                await ShowAlertAsync("Хатогӣ", ex.Message, "Хуб");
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

                var saved = _drains.OrderByDescending(x => x.Id).FirstOrDefault() ?? entity;
                DrainsView.RenderRows([ToDrainItem(saved)]);

                await ShowAlertAsync("Тайёр", "Заҳкаш ба база сабт шуд!", "Хуб");
            }
            catch (Exception ex)
            {
                await ShowAlertAsync("Хатогӣ", ex.Message, "Хуб");
            }
        };

        DrainsView.DeleteRequested += async item =>
        {
            try
            {
                var entity = _drains.FirstOrDefault(d => d.Id == item.Id);
                if (entity is null)
                    return;

                bool confirm = await ShowConfirmAsync("Тасдиқ", $"Заҳкаши «{entity.Name}» нест карда шавад?", "Ҳа", "Не");
                if (!confirm)
                    return;

                await _db.DeleteDrainAsync(entity);
                await ReloadFromDbAsync();
                DrainsView.ClearSessionPreview();
            }
            catch (Exception ex)
            {
                await ShowAlertAsync("Хатогӣ", ex.Message, "Хуб");
            }
        };

        CropsView.RecordAdded += async item =>
        {
            try
            {
                double.TryParse(
                    item.SaltTolerance.Replace(',', '.'),
                    NumberStyles.Any,
                    CultureInfo.InvariantCulture,
                    out double toleranceValue);

                string levelLabel = toleranceValue <= 0
                    ? "Муайян нашудааст"
                    : toleranceValue < 3.0 ? "Паст" : toleranceValue < 6.0 ? "Миёна" : "Баланд";

                string description = string.IsNullOrWhiteSpace(item.Info)
                    ? $"Тобоварӣ: {levelLabel} (EC ≤ {toleranceValue:0.0} dS/m)"
                    : $"Тобоварӣ: {levelLabel} (EC ≤ {toleranceValue:0.0} dS/m) · {item.Info}";

                var entity = new CropInfo
                {
                    Name = item.Name,
                    ImageName = item.ImagePath,
                    MaxSalinityTolerance = toleranceValue,
                    PlantingSeason = toleranceValue > 0 ? $"{toleranceValue:0.0} dS/m" : string.Empty,
                    Description = description
                };

                await _db.SaveCropAsync(entity);
                await ReloadFromDbAsync();

                var saved = _crops.OrderByDescending(x => x.Id).FirstOrDefault() ?? entity;
                CropsView.RenderRows([ToCropItem(saved, item.SaltTolerance, item.Info)]);

                await ShowAlertAsync("Тайёр", "Зироат ба база сабт шуд!", "Хуб");
            }
            catch (Exception ex)
            {
                await ShowAlertAsync("Хатогӣ", ex.Message, "Хуб");
            }
        };

        CropsView.DeleteRequested += async item =>
        {
            try
            {
                var entity = _crops.FirstOrDefault(c => c.Id == item.Id);
                if (entity is null)
                    return;

                bool confirm = await ShowConfirmAsync("Тасдиқ", $"Зироати «{entity.Name}» нест карда шавад?", "Ҳа", "Не");
                if (!confirm)
                    return;

                await _db.DeleteCropAsync(entity);
                await ReloadFromDbAsync();
                CropsView.ClearSessionPreview();
            }
            catch (Exception ex)
            {
                await ShowAlertAsync("Хатогӣ", ex.Message, "Хуб");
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
        {
            await ReloadFromDbAsync();
            return;
        }

        _isLoaded = true;
        await LoadInitialDataAsync();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width <= 0)
            return;

        bool isWide = width >= 860;
        if (_lastWideState == isWide)
            return;

        _lastWideState = isWide;

        double containerWidth = Math.Min(width, 1180);
        AppContainer.WidthRequest = containerWidth;

        WaterView.ApplyResponsive(isWide);
        DrainsView.ApplyResponsive(isWide);
        CropsView.ApplyResponsive(isWide);

        StatsGrid.ColumnDefinitions = isWide
            ? [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)]
            : [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)];

        Grid.SetRow(StatCard1, 0); Grid.SetColumn(StatCard1, 0);
        Grid.SetRow(StatCard2, 0); Grid.SetColumn(StatCard2, 1);
        Grid.SetRow(StatCard3, isWide ? 0 : 1); Grid.SetColumn(StatCard3, isWide ? 2 : 0);
        Grid.SetRow(StatCard4, isWide ? 0 : 1); Grid.SetColumn(StatCard4, isWide ? 3 : 1);

        MiddleGrid.ColumnDefinitions = isWide
            ? [new ColumnDefinition(new GridLength(2, GridUnitType.Star)), new ColumnDefinition(new GridLength(1, GridUnitType.Star))]
            : [new ColumnDefinition(GridLength.Star)];

        Grid.SetRow(RecentCard, 0); Grid.SetColumn(RecentCard, 0);
        Grid.SetRow(QuickActionsCard, isWide ? 0 : 1); Grid.SetColumn(QuickActionsCard, isWide ? 1 : 0);

        BottomNavBar.IsVisible = !isWide;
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
            await ShowAlertAsync("Хатогӣ", ex.Message, "Хуб");
        }
    }

    private async Task ReloadFromDbAsync()
    {
        _waters = await _db.GetMeasurementsAsync();
        _drains = await _db.GetDrainsAsync();
        _crops = await _db.GetCropsAsync();

        WaterCountLabel.Text = _waters.Count.ToString();
        DrainsCountLabel.Text = _drains.Count.ToString();
        CropsCountLabel.Text = _crops.Count.ToString();
        TotalCountLabel.Text = (_waters.Count + _drains.Count + _crops.Count).ToString();

        WaterView.SetCrops(_crops.Select(c => c.Name));
        RenderRecentItems();
    }

    private static WaterSectionView.WaterItem ToWaterItem(WaterMeasurement w) => new(
        w.Id,
        w.Date.ToString("yyyy-MM-dd"),
        w.Well,
        w.Depth.ToString("0.00", CultureInfo.InvariantCulture),
        w.District ?? string.Empty,
        w.Salinity?.ToString("0.0", CultureInfo.InvariantCulture) ?? string.Empty,
        string.Empty,
        w.Note ?? string.Empty,
        w.Latitude,
        w.Longitude);

    private static DrainsSectionView.DrainItem ToDrainItem(DrainRecord d) => new(
        d.Id,
        d.Name,
        d.Type,
        d.Length.ToString("0.##", CultureInfo.InvariantCulture),
        d.Depth?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty,
        d.Condition,
        d.Location ?? string.Empty,
        d.Latitude,
        d.Longitude);

    private static CropsSectionView.CropItem ToCropItem(CropInfo c, string? saltTolerance = null, string? info = null) => new(
        c.Id,
        c.Name,
        saltTolerance ?? (c.MaxSalinityTolerance > 0
            ? c.MaxSalinityTolerance.ToString("0.0", CultureInfo.InvariantCulture)
            : c.PlantingSeason ?? string.Empty),
        info ?? (c.Description ?? string.Empty),
        c.ImageName ?? string.Empty);

    private void RenderRecentItems()
    {
        RecentItemsContainer.Children.Clear();

        var items = new List<(string BoldText, string Details, string Badge, bool IsWarning)>();

        foreach (var w in _waters.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).Take(2))
        {
            string badge = w.Date.Date == DateTime.Today
                ? "Имрӯз"
                : w.Date.Date == DateTime.Today.AddDays(-1)
                    ? "Дирӯз"
                    : w.Date.ToString("dd.MM.yyyy");
            items.Add((w.Well, $" · Чуқурии об {w.Depth:0.00} м", badge, false));
        }

        foreach (var d in _drains.OrderByDescending(x => x.Id).Take(2))
        {
            bool warn = !string.IsNullOrWhiteSpace(d.Condition) &&
                        (d.Condition.Contains("лозим", StringComparison.OrdinalIgnoreCase) ||
                         d.Condition.Contains("Санҷиш", StringComparison.OrdinalIgnoreCase) ||
                         d.Condition.Contains("Таъмир", StringComparison.OrdinalIgnoreCase));
            string typeText = string.IsNullOrWhiteSpace(d.Type) ? "заҳкаш" : d.Type.ToLower();
            string badge = string.IsNullOrWhiteSpace(d.Condition) ? $"{d.Length:0} м" : d.Condition;
            items.Add((d.Name, $" · Заҳкаши {typeText}", badge, warn));
        }

        if (items.Count == 0)
        {
            RecentItemsContainer.Children.Add(new Label
            {
                Text = "Ҳоло сабтҳо вуҷуд надоранд.",
                FontSize = 12,
                TextColor = Color.FromArgb("#718078"),
                Padding = new Thickness(0, 12)
            });
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (i > 0)
                RecentItemsContainer.Children.Add(new BoxView { HeightRequest = 1, BackgroundColor = Color.FromArgb("#e3ebe6") });

            var row = new Grid
            {
                ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
                Padding = new Thickness(0, 12)
            };

            var label = new Label { VerticalOptions = LayoutOptions.Center };
            label.FormattedText = new FormattedString
            {
                Spans =
                {
                    new Span { Text = item.BoldText, FontAttributes = FontAttributes.Bold, FontSize = 12, TextColor = Color.FromArgb("#18352c") },
                    new Span { Text = item.Details, FontSize = 12, TextColor = Color.FromArgb("#18352c") }
                }
            };

            var badge = new Border
            {
                BackgroundColor = Color.FromArgb(item.IsWarning ? "#fff2df" : "#e8f4ec"),
                StrokeThickness = 0,
                Padding = new Thickness(8, 5),
                StrokeShape = new RoundRectangle { CornerRadius = 20 },
                Content = new Label
                {
                    Text = item.Badge,
                    FontSize = 10,
                    TextColor = Color.FromArgb(item.IsWarning ? "#9b641c" : "#27704f")
                }
            };

            row.Add(label, 0, 0);
            row.Add(badge, 1, 0);
            RecentItemsContainer.Children.Add(row);
        }
    }

    private void ShowSection(string key)
    {
        WaterView.ClearSessionPreview();
        DrainsView.ClearSessionPreview();
        CropsView.ClearSessionPreview();

        SectionHome.IsVisible = key == "home";
        WaterView.IsVisible = key == "water";
        DrainsView.IsVisible = key == "drains";
        CropsView.IsVisible = key == "crops";
        ReportsView.IsVisible = key == "reports";

        SetTabState(TopTabHome, TopLblHome, key == "home");
        SetTabState(TopTabWater, TopLblWater, key == "water");
        SetTabState(TopTabDrains, TopLblDrains, key == "drains");
        SetTabState(TopTabCrops, TopLblCrops, key == "crops");
        SetTabState(TopTabReports, TopLblReports, key == "reports");

        SetBottomState(BotIconHome, BotLblHome, key == "home");
        SetBottomState(BotIconWater, BotLblWater, key == "water");
        SetBottomState(BotIconDrains, BotLblDrains, key == "drains");
        SetBottomState(BotIconCrops, BotLblCrops, key == "crops");
        SetBottomState(BotIconReports, BotLblReports, key == "reports");
    }

    private static void SetTabState(Border tab, Label lbl, bool active)
    {
        tab.BackgroundColor = active ? Colors.White : Colors.Transparent;
        lbl.TextColor = active ? Color.FromArgb("#174b3b") : Color.FromArgb("#607168");
    }

    private static void SetBottomState(Label icon, Label lbl, bool active)
    {
        var color = active ? Color.FromArgb("#174b3b") : Color.FromArgb("#78867e");
        icon.TextColor = color;
        lbl.TextColor = color;
        lbl.FontAttributes = active ? FontAttributes.Bold : FontAttributes.None;
    }

    private void OnTabHomeTapped(object? sender, TappedEventArgs e) => ShowSection("home");
    private void OnTabWaterTapped(object? sender, EventArgs e) => ShowSection("water");
    private void OnTabDrainsTapped(object? sender, EventArgs e) => ShowSection("drains");
    private void OnTabCropsTapped(object? sender, EventArgs e) => ShowSection("crops");
    private void OnTabReportsTapped(object? sender, EventArgs e) => ShowSection("reports");

    private async void OnWaterCardTapped(object? sender, TappedEventArgs e)
    {
        var rows = _waters
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.Id)
            .Select(x =>
            {
                bool hasCoords = x.Latitude.HasValue && x.Longitude.HasValue;
                string? coords = hasCoords
                    ? $"{x.Latitude!.Value.ToString("0.0000", CultureInfo.InvariantCulture)}, {x.Longitude!.Value.ToString("0.0000", CultureInfo.InvariantCulture)}"
                    : null;

                var chips = new List<string>
                {
                    $"Чуқурӣ: {x.Depth:0.00} м",
                    $"EC: {(x.Salinity.HasValue ? $"{x.Salinity:0.0} dS/m" : "—")}"
                };

                bool warn = x.Salinity.HasValue && x.Salinity.Value >= 3.0;
                return new CategoryModalRow(
                    RecordId: x.Id,
                    Kind: "water",
                    Icon: "water",
                    Title: $"Чоҳи {x.Well}",
                    District: string.IsNullOrWhiteSpace(x.District) ? "Ноҳия нишон дода нашудааст" : x.District,
                    Badge: x.Date.ToString("dd.MM.yyyy"),
                    Chips: chips,
                    CoordinatesText: coords,
                    Latitude: x.Latitude,
                    Longitude: x.Longitude,
                    DetailsText: string.IsNullOrWhiteSpace(x.Note) ? "Эзоҳ илова нашудааст." : x.Note,
                    IsWarning: warn);
            })
            .ToList();

        await ShowCategoryModalAsync("Ченкунии об", rows);
    }

    private async void OnDrainsCardTapped(object? sender, TappedEventArgs e)
    {
        var rows = _drains
            .OrderByDescending(x => x.Id)
            .Select(x =>
            {
                bool hasCoords = x.Latitude.HasValue && x.Longitude.HasValue;
                string? coords = hasCoords
                    ? $"{x.Latitude!.Value.ToString("0.0000", CultureInfo.InvariantCulture)}, {x.Longitude!.Value.ToString("0.0000", CultureInfo.InvariantCulture)}"
                    : null;

                var chips = new List<string>
                {
                    x.Type,
                    $"Умқ: {(x.Depth.HasValue ? $"{x.Depth:0.0} м" : "—")}",
                    x.Condition
                };

                bool warn = x.Condition is "Таъмирталаб" or "Корношоям" or "Тозакунӣ лозим аст";
                string details = string.IsNullOrWhiteSpace(x.Location)
                    ? $"Ҳолат: {x.Condition}"
                    : $"Ноҳия / хоҷагӣ: {x.Location}\nҲолат: {x.Condition}";

                return new CategoryModalRow(
                    RecordId: x.Id,
                    Kind: "drain",
                    Icon: "drain",
                    Title: x.Name,
                    District: string.IsNullOrWhiteSpace(x.Location) ? x.Type : x.Location,
                    Badge: $"{x.Length:0} м",
                    Chips: chips,
                    CoordinatesText: coords,
                    Latitude: x.Latitude,
                    Longitude: x.Longitude,
                    DetailsText: details,
                    IsWarning: warn);
            })
            .ToList();

        await ShowCategoryModalAsync("Заҳкашҳо", rows);
    }

    private async void OnCropsCardTapped(object? sender, TappedEventArgs e)
    {
        var rows = _crops
            .OrderByDescending(x => x.Id)
            .Select(x =>
            {
                var chips = new List<string>
                {
                    $"EC ≤ {x.MaxSalinityTolerance:0.0} dS/m"
                };

                return new CategoryModalRow(
                    RecordId: x.Id,
                    Kind: "crop",
                    Icon: "crop",
                    Title: x.Name,
                    District: string.IsNullOrWhiteSpace(x.PlantingSeason) ? "Маълумоти агрономӣ" : x.PlantingSeason,
                    Badge: "Зироат",
                    Chips: chips,
                    CoordinatesText: null,
                    Latitude: null,
                    Longitude: null,
                    DetailsText: string.IsNullOrWhiteSpace(x.Description) ? "Тавсиф илова нашудааст." : x.Description,
                    IsWarning: false);
            })
            .ToList();

        await ShowCategoryModalAsync("Зироатҳо", rows);
    }

    private static View CreateCategoryIconView(string iconKey, Color tint)
    {
        string data = iconKey switch
        {
            "water" => "M12 2 C12 2 5 10.5 5 15.2 A7 7 0 0 0 19 15.2 C19 10.5 12 2 12 2 Z",
            "drain" => "M3 13 C6 8, 9 18, 12 13 C15 8, 18 18, 21 13",
            "trash" => "M9 3h6l1 2h4v2H4V5h4l1-2zm-3 6h12l-1 12H7L6 9z",
            _ => "M17 3 C10 3, 5 8, 5 15 C5 18, 6 20, 7 21 L11 17 C15 17, 20 13, 20 6 Z"
        };

        bool isStrokeOnly = iconKey == "drain";
        double size = iconKey == "trash" ? 20 : 22;

        return new ShapesPath
        {
            Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString(data)!,
            Fill = isStrokeOnly ? Brush.Transparent : new SolidColorBrush(tint),
            Stroke = new SolidColorBrush(tint),
            StrokeThickness = isStrokeOnly ? 2.4 : 0,
            StrokeLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            WidthRequest = size,
            HeightRequest = size,
            Aspect = Stretch.Uniform,
            InputTransparent = true,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
    }

    private async Task<bool> DeleteRecordAsync(CategoryModalRow item)
    {
        bool confirm = await ShowConfirmAsync("Тасдиқ", $"Сабти «{item.Title}» нест карда шавад?", "Ҳа", "Не");
        if (!confirm)
            return false;

        try
        {
            switch (item.Kind)
            {
                case "water":
                    var water = _waters.FirstOrDefault(w => w.Id == item.RecordId);
                    if (water is not null)
                        await _db.DeleteMeasurementAsync(water);
                    WaterView.ClearSessionPreview();
                    break;

                case "drain":
                    var drain = _drains.FirstOrDefault(d => d.Id == item.RecordId);
                    if (drain is not null)
                        await _db.DeleteDrainAsync(drain);
                    DrainsView.ClearSessionPreview();
                    break;

                case "crop":
                    var crop = _crops.FirstOrDefault(c => c.Id == item.RecordId);
                    if (crop is not null)
                        await _db.DeleteCropAsync(crop);
                    CropsView.ClearSessionPreview();
                    break;
            }

            await ReloadFromDbAsync();
            return true;
        }
        catch (Exception ex)
        {
            await ShowAlertAsync("Хатогӣ", ex.Message, "Хуб");
            return false;
        }
    }

    private async Task ShowCategoryModalAsync(string sectionTitle, List<CategoryModalRow> rows)
    {
        var list = new VerticalStackLayout { Spacing = 12, Padding = new Thickness(18) };

        void RebuildEmptyState()
        {
            list.Children.Clear();
            list.Children.Add(new Border
            {
                BackgroundColor = Colors.White,
                Stroke = Color.FromArgb("#e3ebe6"),
                StrokeThickness = 1,
                Padding = new Thickness(20),
                StrokeShape = new RoundRectangle { CornerRadius = 16 },
                Content = new Label
                {
                    Text = $"Дар бахши «{sectionTitle}» ҳоло сабт нест.",
                    FontSize = 13,
                    TextColor = Color.FromArgb("#718078"),
                    HorizontalTextAlignment = TextAlignment.Center
                }
            });
        }

        if (rows.Count == 0)
        {
            RebuildEmptyState();
        }
        else
        {
            foreach (var r in rows)
            {
                var cardGrid = new Grid
                {
                    ColumnDefinitions =
                    [
                        new ColumnDefinition(new GridLength(6)),
                        new ColumnDefinition(GridLength.Auto),
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto)
                    ],
                    ColumnSpacing = 12
                };

                cardGrid.Add(new BoxView
                {
                    Color = Color.FromArgb(r.IsWarning ? "#e59a2d" : "#236b50"),
                    CornerRadius = 3
                }, 0, 0);

                cardGrid.Add(new Border
                {
                    BackgroundColor = Color.FromArgb(r.IsWarning ? "#fff4e4" : "#e9f4ed"),
                    StrokeThickness = 0,
                    WidthRequest = 46,
                    HeightRequest = 46,
                    VerticalOptions = LayoutOptions.Start,
                    StrokeShape = new RoundRectangle { CornerRadius = 14 },
                    Content = CreateCategoryIconView(r.Icon, Color.FromArgb(r.IsWarning ? "#b56914" : "#174b3b"))
                }, 1, 0);

                var body = new VerticalStackLayout { Spacing = 6 };

                body.Children.Add(new Label
                {
                    Text = r.Title,
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#18352c")
                });

                body.Children.Add(new Label
                {
                    Text = r.District,
                    FontSize = 12,
                    TextColor = Color.FromArgb("#596b62")
                });

                var chipsRow = new FlexLayout
                {
                    Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap,
                    Direction = Microsoft.Maui.Layouts.FlexDirection.Row,
                    JustifyContent = Microsoft.Maui.Layouts.FlexJustify.Start,
                    AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center
                };

                foreach (var chip in r.Chips)
                {
                    chipsRow.Children.Add(new Border
                    {
                        BackgroundColor = Color.FromArgb("#f2f7f4"),
                        Stroke = Color.FromArgb("#dce6e0"),
                        StrokeThickness = 1,
                        Padding = new Thickness(8, 3),
                        Margin = new Thickness(0, 0, 6, 4),
                        StrokeShape = new RoundRectangle { CornerRadius = 10 },
                        Content = new Label
                        {
                            Text = chip,
                            FontSize = 11,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = Color.FromArgb("#174b3b")
                        }
                    });
                }
                body.Children.Add(chipsRow);

                body.Children.Add(new Label
                {
                    Text = r.CoordinatesText is null ? "Геолокация: мавҷуд нест" : $"GPS: {r.CoordinatesText}",
                    FontSize = 11,
                    TextColor = r.CoordinatesText is null ? Color.FromArgb("#8fa096") : Color.FromArgb("#236b50")
                });

                cardGrid.Add(body, 2, 0);

                var rightStack = new VerticalStackLayout
                {
                    Spacing = 8,
                    HorizontalOptions = LayoutOptions.End,
                    VerticalOptions = LayoutOptions.Start
                };

                rightStack.Children.Add(new Border
                {
                    BackgroundColor = Color.FromArgb(r.IsWarning ? "#fff2df" : "#e8f4ec"),
                    StrokeThickness = 0,
                    Padding = new Thickness(10, 5),
                    StrokeShape = new RoundRectangle { CornerRadius = 16 },
                    Content = new Label
                    {
                        Text = r.Badge,
                        FontSize = 11,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = Color.FromArgb(r.IsWarning ? "#9b641c" : "#27704f")
                    }
                });

                var actionRow = new HorizontalStackLayout
                {
                    Spacing = 6,
                    HorizontalOptions = LayoutOptions.End,
                    VerticalOptions = LayoutOptions.Center
                };

                var deleteChip = new Border
                {
                    BackgroundColor = Color.FromArgb("#fdecec"),
                    Stroke = Color.FromArgb("#f5c2c0"),
                    StrokeThickness = 1,
                    WidthRequest = 38,
                    HeightRequest = 38,
                    InputTransparent = false,
                    StrokeShape = new RoundRectangle { CornerRadius = 12 },
                    Content = CreateCategoryIconView("trash", Color.FromArgb("#b42318"))
                };

                var card = new Border
                {
                    BackgroundColor = Colors.White,
                    Stroke = Color.FromArgb("#e3ebe6"),
                    StrokeThickness = 1,
                    Padding = new Thickness(12, 14),
                    StrokeShape = new RoundRectangle { CornerRadius = 16 },
                    Content = cardGrid
                };

                bool isDeleting = false;
                var deleteTap = new TapGestureRecognizer();
                deleteTap.Tapped += async (_, _) =>
                {
                    if (isDeleting)
                        return;

                    isDeleting = true;
                    try
                    {
                        bool deleted = await DeleteRecordAsync(r);
                        if (!deleted)
                            return;

                        list.Children.Remove(card);
                        if (list.Children.Count == 0)
                            RebuildEmptyState();

                        await ShowAlertAsync("Тайёр", "Сабт нест карда шуд.", "Хуб");
                    }
                    finally
                    {
                        isDeleting = false;
                    }
                };
                deleteChip.GestureRecognizers.Add(deleteTap);

                actionRow.Children.Add(deleteChip);
                actionRow.Children.Add(new Label
                {
                    Text = "›",
                    FontSize = 20,
                    TextColor = Color.FromArgb("#718078"),
                    VerticalOptions = LayoutOptions.Center,
                    InputTransparent = true
                });

                rightStack.Children.Add(actionRow);
                cardGrid.Add(rightStack, 3, 0);

                var tap = new TapGestureRecognizer();
                tap.Tapped += async (_, _) =>
                {
                    if (isDeleting)
                        return;

                    await ShowRecordDetailsModalAsync(sectionTitle, r);
                };
                card.GestureRecognizers.Add(tap);

                list.Children.Add(card);
            }
        }

        var closeBtn = new Button
        {
            Text = "Пӯшидан",
            BackgroundColor = Color.FromArgb("#174b3b"),
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 12,
            HeightRequest = 44,
            Margin = new Thickness(18, 0, 18, 18)
        };
        closeBtn.Clicked += async (_, _) => await Navigation.PopModalAsync();

        var root = new Grid
        {
            RowDefinitions =
            [
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            ]
        };

        root.Add(new Grid
        {
            BackgroundColor = Color.FromArgb("#174b3b"),
            Padding = new Thickness(20, 16),
            Children = { new Label { Text = sectionTitle, FontSize = 18, FontAttributes = FontAttributes.Bold, TextColor = Colors.White } }
        }, 0, 0);
        root.Add(new ScrollView { Content = list }, 0, 1);
        root.Add(closeBtn, 0, 2);

        await Navigation.PushModalAsync(new ContentPage
        {
            BackgroundColor = Color.FromArgb("#f4f7f5"),
            Content = root
        });
    }

    private async Task ShowRecordDetailsModalAsync(string sectionTitle, CategoryModalRow item)
    {
        var content = new VerticalStackLayout { Spacing = 14, Padding = new Thickness(18) };

        var metricsGrid = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)],
            ColumnSpacing = 10,
            RowSpacing = 10
        };

        for (int i = 0; i < item.Chips.Count; i++)
        {
            int row = i / 2;
            int col = i % 2;
            if (row >= metricsGrid.RowDefinitions.Count)
                metricsGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            metricsGrid.Add(new Border
            {
                BackgroundColor = Color.FromArgb("#f4f8f5"),
                Stroke = Color.FromArgb("#dce6e0"),
                StrokeThickness = 1,
                Padding = new Thickness(12, 10),
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = new Label
                {
                    Text = item.Chips[i],
                    FontSize = 13,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#18352c")
                }
            }, col, row);
        }

        content.Children.Add(new Border
        {
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#e3ebe6"),
            StrokeThickness = 1,
            Padding = new Thickness(16),
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Content = new VerticalStackLayout
            {
                Spacing = 10,
                Children =
                {
                    new HorizontalStackLayout
                    {
                        Spacing = 10,
                        VerticalOptions = LayoutOptions.Center,
                        Children =
                        {
                            CreateCategoryIconView(item.Icon, Color.FromArgb("#174b3b")),
                            new Label
                            {
                                Text = item.Title,
                                FontSize = 18,
                                FontAttributes = FontAttributes.Bold,
                                TextColor = Color.FromArgb("#18352c"),
                                VerticalOptions = LayoutOptions.Center
                            }
                        }
                    },
                    new Label { Text = $"{item.District} · {item.Badge}", FontSize = 12, TextColor = Color.FromArgb("#596b62") },
                    metricsGrid,
                    new Label { Text = item.DetailsText, FontSize = 13, TextColor = Color.FromArgb("#43574d"), LineHeight = 1.4 }
                }
            }
        });

        var mapCardStack = new VerticalStackLayout { Spacing = 10 };
        mapCardStack.Children.Add(new Label
        {
            Text = "Ҷойгиршавӣ дар харита",
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#18352c")
        });

        if (item.Latitude.HasValue && item.Longitude.HasValue)
        {
            double lat = item.Latitude.Value;
            double lon = item.Longitude.Value;
            string coordsText = $"{lat.ToString("0.00000", CultureInfo.InvariantCulture)}, {lon.ToString("0.00000", CultureInfo.InvariantCulture)}";

            mapCardStack.Children.Add(new Label
            {
                Text = $"Координатаҳо: {coordsText}",
                FontSize = 12,
                TextColor = Color.FromArgb("#236b50")
            });

            string html = BuildLeafletMapHtml(lat, lon, item.Title);
            mapCardStack.Children.Add(new Border
            {
                HeightRequest = 240,
                Stroke = Color.FromArgb("#dce6e0"),
                StrokeThickness = 1,
                Padding = new Thickness(0),
                StrokeShape = new RoundRectangle { CornerRadius = 14 },
                Content = new WebView
                {
                    Source = new HtmlWebViewSource { Html = html }
                }
            });

            var actionsGrid = new Grid
            {
                ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
                ColumnSpacing = 8
            };

            var openExternalBtn = new Button
            {
                Text = "Кушодан дар харитаи беруна",
                BackgroundColor = Color.FromArgb("#e9f4ed"),
                TextColor = Color.FromArgb("#174b3b"),
                FontAttributes = FontAttributes.Bold,
                CornerRadius = 10,
                HeightRequest = 40
            };
            openExternalBtn.Clicked += async (_, _) =>
            {
                var uri = new Uri($"https://www.openstreetmap.org/?mlat={lat.ToString(CultureInfo.InvariantCulture)}&mlon={lon.ToString(CultureInfo.InvariantCulture)}#map=18/{lat.ToString(CultureInfo.InvariantCulture)}/{lon.ToString(CultureInfo.InvariantCulture)}");
                await Launcher.Default.OpenAsync(uri);
            };

            var copyBtn = new Button
            {
                Text = "GPS",
                BackgroundColor = Color.FromArgb("#f2f7f4"),
                TextColor = Color.FromArgb("#174b3b"),
                FontAttributes = FontAttributes.Bold,
                CornerRadius = 10,
                HeightRequest = 40,
                Padding = new Thickness(14, 0)
            };
            copyBtn.Clicked += async (_, _) =>
            {
                await Clipboard.Default.SetTextAsync(coordsText);
                await ShowAlertAsync("Нусхабардорӣ шуд", coordsText, "Хуб");
            };

            actionsGrid.Add(openExternalBtn, 0, 0);
            actionsGrid.Add(copyBtn, 1, 0);
            mapCardStack.Children.Add(actionsGrid);
        }
        else
        {
            mapCardStack.Children.Add(new Label
            {
                Text = "Барои ин сабт координатаҳои GPS сабт нашудаанд.",
                FontSize = 12,
                TextColor = Color.FromArgb("#718078")
            });
        }

        content.Children.Add(new Border
        {
            BackgroundColor = Colors.White,
            Stroke = Color.FromArgb("#e3ebe6"),
            StrokeThickness = 1,
            Padding = new Thickness(16),
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            Content = mapCardStack
        });

        var backBtn = new Button
        {
            Text = "Бозгашт",
            BackgroundColor = Color.FromArgb("#174b3b"),
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 12,
            HeightRequest = 44,
            Margin = new Thickness(18, 0, 18, 18)
        };
        backBtn.Clicked += async (_, _) => await Navigation.PopModalAsync();

        var root = new Grid
        {
            RowDefinitions =
            [
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            ]
        };

        root.Add(new Grid
        {
            BackgroundColor = Color.FromArgb("#174b3b"),
            Padding = new Thickness(20, 16),
            Children = { new Label { Text = $"{sectionTitle} · Тафсилот", FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = Colors.White } }
        }, 0, 0);
        root.Add(new ScrollView { Content = content }, 0, 1);
        root.Add(backBtn, 0, 2);

        await Navigation.PushModalAsync(new ContentPage
        {
            BackgroundColor = Color.FromArgb("#f4f7f5"),
            Content = root
        });
    }

    private static string BuildLeafletMapHtml(double lat, double lon, string title)
    {
        string latStr = lat.ToString(CultureInfo.InvariantCulture);
        string lonStr = lon.ToString(CultureInfo.InvariantCulture);
        string safeTitle = System.Net.WebUtility.HtmlEncode(title);

        return $$"""
        <!DOCTYPE html>
        <html>
        <head>
          <meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=1.0"/>
          <link rel="stylesheet" href="https://unpkg.com/leaflet@1.9.4/dist/leaflet.css"/>
          <script src="https://unpkg.com/leaflet@1.9.4/dist/leaflet.js"></script>
          <style>
            html, body, #map { height: 100%; margin: 0; padding: 0; background: #e9f2ed; font-family: system-ui, -apple-system, sans-serif; }
            .leaflet-control-attribution { display: none !important; }
            .layer-switch {
              position: absolute;
              top: 10px;
              right: 10px;
              z-index: 1000;
              display: flex;
              gap: 4px;
              background: rgba(255, 255, 255, 0.94);
              padding: 3px;
              border-radius: 10px;
              box-shadow: 0 2px 10px rgba(0, 0, 0, 0.16);
              border: 1px solid #dce6e0;
            }
            .layer-btn {
              border: 0;
              background: transparent;
              color: #18352c;
              font-size: 11px;
              font-weight: 700;
              padding: 6px 10px;
              border-radius: 8px;
              cursor: pointer;
            }
            .layer-btn.active {
              background: #174b3b;
              color: #ffffff;
            }
            .fallback {
              position: relative;
              width: 100%;
              height: 100%;
              background:
                linear-gradient(to right, rgba(23,75,59,0.08) 1px, transparent 1px),
                linear-gradient(to bottom, rgba(23,75,59,0.08) 1px, transparent 1px),
                radial-gradient(circle at 50% 45%, #ffffff 0%, #e4efe9 100%);
              background-size: 28px 28px, 28px 28px, 100% 100%;
              display: flex;
              flex-direction: column;
              align-items: center;
              justify-content: center;
              text-align: center;
              padding: 16px;
              box-sizing: border-box;
            }
            .pin-dot {
              width: 18px;
              height: 18px;
              border-radius: 50%;
              background: #174b3b;
              border: 4px solid #ffffff;
              box-shadow: 0 4px 14px rgba(23,75,59,0.35);
              margin-bottom: 10px;
            }
            .card {
              background: rgba(255,255,255,0.95);
              border: 1px solid #d5e2da;
              border-radius: 12px;
              padding: 10px 14px;
              color: #18352c;
              max-width: 92%;
            }
            .title { font-size: 13px; font-weight: 700; margin-bottom: 3px; }
            .coords { font-size: 11px; color: #236b50; }
            .sub { font-size: 10px; color: #6b7d73; margin-top: 4px; }
          </style>
        </head>
        <body>
          <div class="layer-switch">
            <button id="btnStreet" class="layer-btn active" type="button" onclick="setLayer('street')">Харита</button>
            <button id="btnSatellite" class="layer-btn" type="button" onclick="setLayer('satellite')">Моҳвора</button>
          </div>
          <div id="map"></div>
          <script>
            var map = null;
            var streetLayer = null;
            var satLayer = null;
            var satLabels = null;
            var currentLayer = null;
            var failedTiles = 0;

            function showFallback(reason) {
              var sw = document.querySelector('.layer-switch');
              if (sw) sw.style.display = 'none';
              var mapEl = document.getElementById('map');
              if (!mapEl || mapEl.dataset.fallbackShown) return;
              mapEl.dataset.fallbackShown = '1';
              mapEl.innerHTML =
                '<div class="fallback">' +
                  '<div class="pin-dot"></div>' +
                  '<div class="card">' +
                    '<div class="title">{{safeTitle}}</div>' +
                    '<div class="coords">GPS: {{latStr}}, {{lonStr}}</div>' +
                    '<div class="sub">' + reason + '</div>' +
                  '</div>' +
                '</div>';
            }

            function bindErrorCounter(layer) {
              layer.on('tileerror', function() {
                failedTiles++;
                if (failedTiles >= 8 && map) {
                  map.remove();
                  map = null;
                  showFallback('Сервери тайлҳо дастрас нест · харитаи берунаро кушоед');
                }
              });
            }

            function setLayer(mode) {
              if (!map) return;
              failedTiles = 0;

              if (currentLayer) map.removeLayer(currentLayer);
              if (satLabels && map.hasLayer(satLabels)) map.removeLayer(satLabels);

              if (mode === 'satellite') {
                currentLayer = satLayer;
                currentLayer.addTo(map);
                satLabels.addTo(map);
                document.getElementById('btnSatellite').classList.add('active');
                document.getElementById('btnStreet').classList.remove('active');
              } else {
                currentLayer = streetLayer;
                currentLayer.addTo(map);
                document.getElementById('btnStreet').classList.add('active');
                document.getElementById('btnSatellite').classList.remove('active');
              }
            }

            try {
              if (typeof L === 'undefined') {
                showFallback('Картаи офлайн · харитаи берунаро кушоед');
              } else {
                map = L.map('map', {
                  zoomControl: true,
                  attributionControl: false,
                  minZoom: 2,
                  maxZoom: 22
                }).setView([{{latStr}}, {{lonStr}}], 18);

                streetLayer = L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Street_Map/MapServer/tile/{z}/{y}/{x}', {
                  minZoom: 2,
                  maxZoom: 22,
                  maxNativeZoom: 19
                });

                satLayer = L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}', {
                  minZoom: 2,
                  maxZoom: 22,
                  maxNativeZoom: 18
                });

                satLabels = L.tileLayer('https://server.arcgisonline.com/ArcGIS/rest/services/Reference/World_Boundaries_and_Places/MapServer/tile/{z}/{y}/{x}', {
                  minZoom: 2,
                  maxZoom: 22,
                  maxNativeZoom: 19
                });

                bindErrorCounter(streetLayer);
                bindErrorCounter(satLayer);

                setLayer('street');
                L.marker([{{latStr}}, {{lonStr}}]).addTo(map).bindPopup("{{safeTitle}}").openPopup();
              }
            } catch (e) {
              showFallback('Хатои боркунии харита · харитаи берунаро кушоед');
            }
          </script>
        </body>
        </html>
        """;
    }

    private async Task ExportWaterCsvAsync()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Id,Well,Date,Depth,District,Salinity_dS_m,Note,Latitude,Longitude");
        foreach (var w in _waters)
            sb.AppendLine($"{w.Id},\"{w.Well}\",{w.Date:yyyy-MM-dd},{w.Depth.ToString(CultureInfo.InvariantCulture)},\"{w.District}\",{w.Salinity?.ToString(CultureInfo.InvariantCulture) ?? ""},\"{w.Note}\",{w.Latitude?.ToString(CultureInfo.InvariantCulture) ?? ""},{w.Longitude?.ToString(CultureInfo.InvariantCulture) ?? ""}");

        await SaveExportFileAsync("water_measurements.csv", sb.ToString());
    }

    private async Task ExportDrainsCsvAsync()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Id,Name,Type,Length,Depth,Condition,Location,Latitude,Longitude");
        foreach (var d in _drains)
            sb.AppendLine($"{d.Id},\"{d.Name}\",\"{d.Type}\",{d.Length.ToString(CultureInfo.InvariantCulture)},{d.Depth?.ToString(CultureInfo.InvariantCulture) ?? ""},\"{d.Condition}\",\"{d.Location}\",{d.Latitude?.ToString(CultureInfo.InvariantCulture) ?? ""},{d.Longitude?.ToString(CultureInfo.InvariantCulture) ?? ""}");

        await SaveExportFileAsync("drain_records.csv", sb.ToString());
    }

    private async Task ExportJsonAsync()
    {
        var payload = new
        {
            ExportedAt = DateTime.Now,
            Waters = _waters,
            Drains = _drains,
            Crops = _crops
        };

        string json = JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true });
        await SaveExportFileAsync("melaratsiya_export.json", json);
    }

    private async Task SaveExportFileAsync(string fileName, string content)
    {
        string path = IOPath.Combine(FileSystem.AppDataDirectory, fileName);
        await File.WriteAllTextAsync(path, content, Encoding.UTF8);
        await ShowAlertAsync("Содир шуд", $"Файл дар {path} сабт шуд.", "Хуб");
    }

    private Task ShowAlertAsync(string title, string message, string cancel)
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page ?? this;
        return page.DisplayAlertAsync(title, message, cancel);
    }

    private Task<bool> ShowConfirmAsync(string title, string message, string accept, string cancel)
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page ?? this;
        return page.DisplayAlertAsync(title, message, accept, cancel);
    }
}