namespace Melaratsiya.Views;

public partial class CropsSectionView : ContentView
{
    public record CropItem(int Id, string Name, string Area, string SafeDepth, string Status, string ImagePath = "");

    public event Action<CropItem>? RecordAdded;
    public event Func<CropItem, Task>? DeleteRequested;

    private string _selectedImagePath = string.Empty;

    public CropsSectionView()
    {
        InitializeComponent();
    }

    public void ApplyResponsive(bool isWide)
    {
        var children = CropFormGrid.Children.OfType<View>().ToList();
        CropFormGrid.ColumnDefinitions.Clear();
        CropFormGrid.RowDefinitions.Clear();

        if (isWide)
        {
            CropFormGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            CropFormGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            int maxRow = children.Count == 0 ? 0 : children.Max(c => Grid.GetRow(c)) + 1;
            for (int r = 0; r < maxRow; r++)
                CropFormGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            foreach (var child in children)
            {
                int r = Grid.GetRow(child);
                int c = Grid.GetColumn(child);
                if (r == 2)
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
            CropFormGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            int idx = 0;
            foreach (var child in children)
            {
                CropFormGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                Grid.SetRow(child, idx++);
                Grid.SetColumn(child, 0);
                Grid.SetColumnSpan(child, 1);
            }
        }
    }

    public void RenderRows(IEnumerable<CropItem> items)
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

            View thumbView;
            if (!string.IsNullOrWhiteSpace(item.ImagePath) && File.Exists(item.ImagePath))
            {
                thumbView = new Border
                {
                    WidthRequest = 64,
                    HeightRequest = 64,
                    Padding = new Thickness(0),
                    StrokeThickness = 1,
                    Stroke = Color.FromArgb("#dce6e0"),
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.Fill,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                    Content = new Image
                    {
                        Source = ImageSource.FromFile(item.ImagePath),
                        Aspect = Aspect.AspectFill,
                        HorizontalOptions = LayoutOptions.Fill,
                        VerticalOptions = LayoutOptions.Fill
                    }
                };
            }
            else
            {
                thumbView = new Border
                {
                    WidthRequest = 64,
                    HeightRequest = 64,
                    Padding = new Thickness(0),
                    BackgroundColor = Color.FromArgb("#e9f4ed"),
                    StrokeThickness = 1,
                    Stroke = Color.FromArgb("#dce6e0"),
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.Fill,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                    Content = new Label
                    {
                        Text = "🌾",
                        FontSize = 24,
                        HorizontalOptions = LayoutOptions.Center,
                        VerticalOptions = LayoutOptions.Center
                    }
                };
            }

            var infoStack = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Spacing = 2 };
            infoStack.Children.Add(new Label
            {
                Text = item.Name,
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#18352c")
            });
            infoStack.Children.Add(new Label
            {
                Text = item.Area == "—" ? item.Status : $"{item.Area} га · {item.Status}",
                FontSize = 11,
                TextColor = Color.FromArgb("#718078")
            });

            var depthLbl = new Label
            {
                Text = item.SafeDepth == "—" ? "—" : $"Об ≥ {item.SafeDepth} м",
                FontSize = 11,
                TextColor = Color.FromArgb("#236b50"),
                VerticalOptions = LayoutOptions.Center
            };

            var statusLbl = new Label
            {
                Text = item.Status,
                FontSize = 11,
                TextColor = Color.FromArgb("#27704f"),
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

            Grid.SetColumn(thumbView, 0);
            Grid.SetColumn(infoStack, 1);
            Grid.SetColumn(depthLbl, 2);
            Grid.SetColumn(statusLbl, 3);
            Grid.SetColumn(delBtn, 4);

            grid.Children.Add(thumbView);
            grid.Children.Add(infoStack);
            grid.Children.Add(depthLbl);
            grid.Children.Add(statusLbl);
            grid.Children.Add(delBtn);

            RowsContainer.Children.Add(grid);

            if (i < list.Count - 1)
                RowsContainer.Children.Add(new BoxView { HeightRequest = 1, BackgroundColor = Color.FromArgb("#e3ebe6") });
        }
    }

    private async void OnPickPhotoClicked(object? sender, EventArgs e)
    {
        try
        {
            var results = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions
            {
                Title = "Сурати зироатро интихоб кунед"
            });

            var result = results?.FirstOrDefault();
            if (result is null)
                return;

            string photosDir = Path.Combine(FileSystem.AppDataDirectory, "crop_photos");
            Directory.CreateDirectory(photosDir);

            string ext = Path.GetExtension(result.FileName);
            if (string.IsNullOrWhiteSpace(ext))
                ext = ".jpg";

            string destPath = Path.Combine(photosDir, $"{Guid.NewGuid()}{ext}");
            await using var sourceStream = await result.OpenReadAsync();
            await using var destStream = File.Create(destPath);
            await sourceStream.CopyToAsync(destStream);

            _selectedImagePath = destPath;
            SelectedPhotoNameLabel.Text = result.FileName;
            CropPreviewImage.Source = ImageSource.FromFile(destPath);
            CropPreviewImage.IsVisible = true;
            PreviewPlaceholderIcon.IsVisible = false;
        }
        catch (Exception ex)
        {
            await (Application.Current?.Windows.FirstOrDefault()?.Page?.DisplayAlertAsync("Хатогӣ", $"Сурат интихоб нашуд: {ex.Message}", "Хуб") ?? Task.CompletedTask);
        }
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        string name = CropNameEntry.Text?.Trim() ?? string.Empty;
        string area = CropAreaEntry.Text?.Trim() ?? string.Empty;
        string safeDepth = CropSafeDepthEntry.Text?.Trim() ?? string.Empty;
        string status = CropStatusEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(name))
        {
            await (Application.Current?.Windows.FirstOrDefault()?.Page?.DisplayAlertAsync("Маълумот нопурра аст", "Номи зироатро ворид кунед.", "Хуб") ?? Task.CompletedTask);
            return;
        }

        var record = new CropItem(
            0,
            name,
            string.IsNullOrWhiteSpace(area) ? "—" : area,
            string.IsNullOrWhiteSpace(safeDepth) ? "—" : safeDepth,
            string.IsNullOrWhiteSpace(status) ? "Хуб" : status,
            _selectedImagePath);

        CropNameEntry.Text = string.Empty;
        CropAreaEntry.Text = string.Empty;
        CropSafeDepthEntry.Text = string.Empty;
        CropStatusEntry.Text = string.Empty;

        _selectedImagePath = string.Empty;
        SelectedPhotoNameLabel.Text = "Сурат интихоб нашудааст";
        CropPreviewImage.Source = null;
        CropPreviewImage.IsVisible = false;
        PreviewPlaceholderIcon.IsVisible = true;

        RecordAdded?.Invoke(record);
    }
}