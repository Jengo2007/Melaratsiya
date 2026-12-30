using System.Globalization;
using Melaratsiya.Services;

namespace Melaratsiya.Views;

public partial class WaterSectionView : ContentView
{
    public record WaterItem(
        int Id,
        string Date,
        string Well,
        string Depth,
        string District,
        string Salinity,
        string Crop,
        string Note,
        double? Latitude = null,
        double? Longitude = null);

    public event Action<WaterItem>? RecordAdded;
    public event Func<WaterItem, Task>? DeleteRequested;

    private double? _latitude;
    private double? _longitude;

    public WaterSectionView()
    {
        InitializeComponent();
    }

    public void ClearSessionPreview()
    {
        RowsContainer.Children.Clear();
        if (RowsContainer.Parent is Border card)
            card.IsVisible = false;
    }

    public void SetCrops(IEnumerable<string> cropNames)
    {
        var selected = CropPicker.SelectedItem as string;
        var list = cropNames
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();

        CropPicker.ItemsSource = list;

        if (!string.IsNullOrWhiteSpace(selected) && list.Contains(selected))
            CropPicker.SelectedItem = selected;
    }

    public void ApplyResponsive(bool isWide)
    {
        var children = WaterFormGrid.Children.OfType<View>().ToList();
        WaterFormGrid.ColumnDefinitions.Clear();
        WaterFormGrid.RowDefinitions.Clear();

        if (isWide)
        {
            WaterFormGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            WaterFormGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            int maxRow = children.Count == 0 ? 0 : children.Max(c => Grid.GetRow(c)) + 1;
            for (int r = 0; r < maxRow; r++)
                WaterFormGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            foreach (var child in children)
            {
                int r = Grid.GetRow(child);
                int c = Grid.GetColumn(child);
                if (r is 2 or 3)
                {
                    Grid.SetColumn(child, 0);
                    Grid.SetColumnSpan(child, 2);
                }
                else
                {
                    Grid.SetColumnSpan(child, 1);
                    Grid.SetColumn(child, c);
                }
                Grid.SetRow(child, r);
            }
        }
        else
        {
            WaterFormGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            int idx = 0;
            foreach (var child in children)
            {
                WaterFormGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                Grid.SetRow(child, idx++);
                Grid.SetColumn(child, 0);
                Grid.SetColumnSpan(child, 1);
            }
        }
    }

    public void RenderRows(IEnumerable<WaterItem> items)
    {
        RowsContainer.Children.Clear();
        var list = items.Reverse().Take(1).ToList();

        if (RowsContainer.Parent is Border card)
            card.IsVisible = list.Count > 0;

        for (int i = 0; i < list.Count; i++)
        {
            var item = list[i];
            var grid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 10,
                Padding = new Thickness(0, 10)
            };

            string cropPart = string.IsNullOrWhiteSpace(item.Crop) ? "" : $" · {item.Crop}";
            var dateLbl = new Label
            {
                Text = DateTime.TryParse(item.Date, out var dt) ? dt.ToString("dd.MM.yyyy") : item.Date,
                FontSize = 11,
                TextColor = Color.FromArgb("#43574d"),
                VerticalOptions = LayoutOptions.Center
            };

            var mainStack = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Spacing = 2 };
            mainStack.Children.Add(new Label
            {
                Text = $"{item.Well} · {item.Depth} м{cropPart}",
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#18352c")
            });

            if (item.Latitude.HasValue && item.Longitude.HasValue)
            {
                mainStack.Children.Add(new Label
                {
                    Text = $"📍 {item.Latitude.Value.ToString("0.0000", CultureInfo.InvariantCulture)}, {item.Longitude.Value.ToString("0.0000", CultureInfo.InvariantCulture)}",
                    FontSize = 10,
                    TextColor = Color.FromArgb("#236b50")
                });
            }

            var distLbl = new Label
            {
                Text = string.IsNullOrWhiteSpace(item.District) ? "—" : item.District,
                FontSize = 11,
                TextColor = Color.FromArgb("#718078"),
                VerticalOptions = LayoutOptions.Center
            };

            var salLbl = new Label
            {
                Text = string.IsNullOrWhiteSpace(item.Salinity) ? "—" : $"EC {item.Salinity}",
                FontSize = 11,
                TextColor = Color.FromArgb("#236b50"),
                VerticalOptions = LayoutOptions.Center
            };

            var delBtn = new Button
            {
                Text = "🗑",
                FontSize = 13,
                BackgroundColor = Color.FromArgb("#fdecec"),
                TextColor = Color.FromArgb("#b42318"),
                CornerRadius = 8,
                WidthRequest = 34,
                HeightRequest = 34,
                Padding = new Thickness(0),
                VerticalOptions = LayoutOptions.Center
            };
            delBtn.Clicked += async (_, _) =>
            {
                if (DeleteRequested is not null)
                    await DeleteRequested.Invoke(item);
            };

            Grid.SetColumn(dateLbl, 0);
            Grid.SetColumn(mainStack, 1);
            Grid.SetColumn(distLbl, 2);
            Grid.SetColumn(salLbl, 3);
            Grid.SetColumn(delBtn, 4);

            grid.Children.Add(dateLbl);
            grid.Children.Add(mainStack);
            grid.Children.Add(distLbl);
            grid.Children.Add(salLbl);
            grid.Children.Add(delBtn);

            RowsContainer.Children.Add(grid);
        }
    }

    private Page? GetHostPage() => Application.Current?.Windows.FirstOrDefault()?.Page;

    private void SetCoordinates(double lat, double lon)
    {
        _latitude = lat;
        _longitude = lon;
        WaterLocationCoordsLabel.Text =
            $"📍 {lat.ToString("0.00000", CultureInfo.InvariantCulture)}, {lon.ToString("0.00000", CultureInfo.InvariantCulture)}";
    }

    private async void OnPickOnMapClicked(object? sender, EventArgs e)
    {
        var hostPage = GetHostPage();
        if (hostPage is null)
            return;

        var pickerPage = new MapPickerPage(_latitude, _longitude);
        await hostPage.Navigation.PushModalAsync(pickerPage);
        var coords = await pickerPage.WaitForResultAsync();

        if (coords.HasValue)
            SetCoordinates(coords.Value.Lat, coords.Value.Lon);
    }

    private async void OnGetLocationClicked(object? sender, EventArgs e)
    {
        var hostPage = GetHostPage();

        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

            if (status != PermissionStatus.Granted)
            {
                WaterLocationCoordsLabel.Text = "Иҷозати GPS дода нашуд";
                if (hostPage is not null)
                    await hostPage.DisplayAlertAsync("Геолокатсия", "Барои муайян кардани ҷойгиршавӣ иҷозати GPS-ро диҳед.", "Хуб");
                return;
            }

            if (!await DeviceLocationHelper.IsLocationEnabledAsync())
            {
                bool openSettings = hostPage is not null && await hostPage.DisplayAlertAsync(
                    "GPS хомӯш аст",
                    "Геолокатсияи телефон хомӯш аст. Танзимотро кушода GPS-ро фаъол мекунед?",
                    "Кушодан",
                    "Бекор");

                if (openSettings)
                    await DeviceLocationHelper.OpenLocationSettingsAsync();

                return;
            }

            WaterLocationCoordsLabel.Text = "Муайян кардани ҷойгиршавӣ...";
            var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
            var location = await Geolocation.Default.GetLocationAsync(request) ?? await Geolocation.Default.GetLastKnownLocationAsync();

            if (location is null)
            {
                WaterLocationCoordsLabel.Text = "Координата ёфт нашуд";
                if (hostPage is not null)
                    await hostPage.DisplayAlertAsync("Геолокатсия", "GPS ё ҷойгиршавии дастгоҳ дастрас нест.", "Хуб");
                return;
            }

            SetCoordinates(location.Latitude, location.Longitude);
        }
        catch (Exception ex)
        {
            WaterLocationCoordsLabel.Text = "Координатаҳо гирифта нашудаанд";
            if (hostPage is not null)
                await hostPage.DisplayAlertAsync("Хатогии геолокатсия", ex.Message, "Хуб");
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        string well = WellEntry.Text?.Trim() ?? string.Empty;
        string depth = DepthEntry.Text?.Trim() ?? string.Empty;
        string district = DistrictEntry.Text?.Trim() ?? string.Empty;
        string salinity = SalinityEntry.Text?.Trim() ?? string.Empty;
        string crop = CropPicker.SelectedItem as string ?? string.Empty;
        string note = WaterNoteEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(well) || string.IsNullOrWhiteSpace(depth))
        {
            var hostPage = GetHostPage();
            if (hostPage is not null)
                await hostPage.DisplayAlertAsync("Маълумот нопурра аст", "Рақами чоҳ ва чуқурии обро ворид кунед.", "Хуб");
            return;
        }

        var record = new WaterItem(
            0,
            DateTime.Today.ToString("yyyy-MM-dd"),
            well,
            depth,
            district,
            salinity,
            crop,
            note,
            _latitude,
            _longitude);

        WellEntry.Text = string.Empty;
        DistrictEntry.Text = string.Empty;
        DepthEntry.Text = string.Empty;
        SalinityEntry.Text = string.Empty;
        CropPicker.SelectedIndex = -1;
        WaterNoteEntry.Text = string.Empty;
        _latitude = null;
        _longitude = null;
        WaterLocationCoordsLabel.Text = "Координатаҳо гирифта нашудаанд";

        RecordAdded?.Invoke(record);
    }
}