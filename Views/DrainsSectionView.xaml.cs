using System.Globalization;

namespace Melaratsiya.Views;

public partial class DrainsSectionView : ContentView
{
    public record DrainItem(
        int Id,
        string Name,
        string Type,
        string Length,
        string Depth,
        string Condition,
        string Location,
        double? Latitude = null,
        double? Longitude = null);

    public event Action<DrainItem>? RecordAdded;
    public event Func<DrainItem, Task>? DeleteRequested;

    private double? _latitude;
    private double? _longitude;

    public DrainsSectionView()
    {
        InitializeComponent();
        if (DrainTypePicker.Items.Count > 0) DrainTypePicker.SelectedIndex = 0;
        if (DrainConditionPicker.Items.Count > 0) DrainConditionPicker.SelectedIndex = 0;
    }

    public void ApplyResponsive(bool isWide)
    {
        var children = DrainFormGrid.Children.OfType<View>().ToList();
        DrainFormGrid.ColumnDefinitions.Clear();
        DrainFormGrid.RowDefinitions.Clear();

        if (isWide)
        {
            DrainFormGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            DrainFormGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            int maxRow = children.Count == 0 ? 0 : children.Max(c => Grid.GetRow(c)) + 1;
            for (int r = 0; r < maxRow; r++)
                DrainFormGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            foreach (var child in children)
            {
                Grid.SetRow(child, Grid.GetRow(child));
                Grid.SetColumn(child, Grid.GetColumn(child));
                Grid.SetColumnSpan(child, 1);
            }
        }
        else
        {
            DrainFormGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            int idx = 0;
            foreach (var child in children)
            {
                DrainFormGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                Grid.SetRow(child, idx++);
                Grid.SetColumn(child, 0);
                Grid.SetColumnSpan(child, 1);
            }
        }
    }

    public void RenderRows(IEnumerable<DrainItem> items)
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
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 10,
                Padding = new Thickness(0, 10)
            };

            var nameStack = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Spacing = 2 };
            nameStack.Children.Add(new Label
            {
                Text = item.Name,
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#18352c")
            });

            if (item.Latitude.HasValue && item.Longitude.HasValue)
            {
                nameStack.Children.Add(new Label
                {
                    Text = $"📍 {item.Latitude.Value.ToString("0.0000", CultureInfo.InvariantCulture)}, {item.Longitude.Value.ToString("0.0000", CultureInfo.InvariantCulture)}",
                    FontSize = 10,
                    TextColor = Color.FromArgb("#236b50")
                });
            }

            var typeLbl = new Label
            {
                Text = item.Type,
                FontSize = 11,
                TextColor = Color.FromArgb("#43574d"),
                VerticalOptions = LayoutOptions.Center
            };

            var lenLbl = new Label
            {
                Text = $"{item.Length} м",
                FontSize = 11,
                TextColor = Color.FromArgb("#43574d"),
                VerticalOptions = LayoutOptions.Center
            };

            bool isWarn = item.Condition is "Таъмирталаб" or "Корношоям" or "Тозакунӣ лозим аст";
            var badge = new Border
            {
                BackgroundColor = isWarn ? Color.FromArgb("#fff2df") : Color.FromArgb("#e8f4ec"),
                StrokeThickness = 0,
                Padding = new Thickness(8, 5),
                VerticalOptions = LayoutOptions.Center,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 20 },
                Content = new Label
                {
                    Text = item.Condition,
                    FontSize = 10,
                    TextColor = isWarn ? Color.FromArgb("#9b641c") : Color.FromArgb("#27704f")
                }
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

            Grid.SetColumn(nameStack, 0);
            Grid.SetColumn(typeLbl, 1);
            Grid.SetColumn(lenLbl, 2);
            Grid.SetColumn(badge, 3);
            Grid.SetColumn(delBtn, 4);

            grid.Children.Add(nameStack);
            grid.Children.Add(typeLbl);
            grid.Children.Add(lenLbl);
            grid.Children.Add(badge);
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
            DrainLocationCoordsLabel.Text = "Муайян кардани ҷойгиршавӣ...";
            var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
            var location = await Geolocation.Default.GetLocationAsync(request) ?? await Geolocation.Default.GetLastKnownLocationAsync();

            if (location is null)
            {
                DrainLocationCoordsLabel.Text = "Координата ёфт нашуд";
                await (Application.Current?.Windows.FirstOrDefault()?.Page?.DisplayAlertAsync("Геолокатсия", "GPS ё ҷойгиршавии дастгоҳ дастрас нест.", "Хуб") ?? Task.CompletedTask);
                return;
            }

            _latitude = location.Latitude;
            _longitude = location.Longitude;
            DrainLocationCoordsLabel.Text = $"📍 {_latitude.Value.ToString("0.00000", CultureInfo.InvariantCulture)}, {_longitude.Value.ToString("0.00000", CultureInfo.InvariantCulture)}";
        }
        catch (Exception ex)
        {
            DrainLocationCoordsLabel.Text = "Координатаҳо гирифта нашудаанд";
            await (Application.Current?.Windows.FirstOrDefault()?.Page?.DisplayAlertAsync("Хатогии геолокатсия", ex.Message, "Хуб") ?? Task.CompletedTask);
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        string name = DrainNameEntry.Text?.Trim() ?? string.Empty;
        string type = DrainTypePicker.SelectedItem as string ?? "Кушода";
        string length = DrainLengthEntry.Text?.Trim() ?? string.Empty;
        string depth = DrainDepthEntry.Text?.Trim() ?? string.Empty;
        string condition = DrainConditionPicker.SelectedItem as string ?? "Хуб";
        string location = DrainLocationEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(length))
        {
            await (Application.Current?.Windows.FirstOrDefault()?.Page?.DisplayAlertAsync("Маълумот нопурра аст", "Ном/рақами заҳкаш ва дарозиро ворид кунед.", "Хуб") ?? Task.CompletedTask);
            return;
        }

        var record = new DrainItem(0, name, type, length, depth, condition, location, _latitude, _longitude);
        DrainNameEntry.Text = string.Empty;
        if (DrainTypePicker.Items.Count > 0) DrainTypePicker.SelectedIndex = 0;
        DrainLengthEntry.Text = string.Empty;
        DrainDepthEntry.Text = string.Empty;
        if (DrainConditionPicker.Items.Count > 0) DrainConditionPicker.SelectedIndex = 0;
        DrainLocationEntry.Text = string.Empty;
        _latitude = null;
        _longitude = null;
        DrainLocationCoordsLabel.Text = "Координатаҳо гирифта нашудаанд";

        RecordAdded?.Invoke(record);
    }
}