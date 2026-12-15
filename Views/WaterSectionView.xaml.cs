using System.Globalization;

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
        var list = items.Reverse().ToList();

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

            if (i < list.Count - 1)
                RowsContainer.Children.Add(new BoxView { HeightRequest = 1, BackgroundColor = Color.FromArgb("#e3ebe6") });
        }
    }

    private async void OnGetLocationClicked(object? sender, EventArgs e)
    {
        try
        {
            WaterLocationCoordsLabel.Text = "Муайян кардани ҷойгиршавӣ...";
            var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
            var location = await Geolocation.Default.GetLocationAsync(request) ?? await Geolocation.Default.GetLastKnownLocationAsync();

            if (location is null)
            {
                WaterLocationCoordsLabel.Text = "Координата ёфт нашуд";
                await (Application.Current?.Windows.FirstOrDefault()?.Page?.DisplayAlertAsync("Геолокатсия", "GPS ё ҷойгиршавии дастгоҳ дастрас нест.", "Хуб") ?? Task.CompletedTask);
                return;
            }

            _latitude = location.Latitude;
            _longitude = location.Longitude;
            WaterLocationCoordsLabel.Text = $"📍 {_latitude.Value.ToString("0.00000", CultureInfo.InvariantCulture)}, {_longitude.Value.ToString("0.00000", CultureInfo.InvariantCulture)}";
        }
        catch (Exception ex)
        {
            WaterLocationCoordsLabel.Text = "Координатаҳо гирифта нашудаанд";
            await (Application.Current?.Windows.FirstOrDefault()?.Page?.DisplayAlertAsync("Хатогии геолокатсия", ex.Message, "Хуб") ?? Task.CompletedTask);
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
            await (Application.Current?.Windows.FirstOrDefault()?.Page?.DisplayAlertAsync("Маълумот нопурра аст", "Рақами чоҳ ва чуқурии обро ворид кунед.", "Хуб") ?? Task.CompletedTask);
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