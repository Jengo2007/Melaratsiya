using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.Input;
using Melaratsiya.Models;
using Melaratsiya.Services;

namespace Melaratsiya.ViewModels;

public partial class CropsViewModel : INotifyPropertyChanged
{
    private readonly DatabaseService _databaseService;

    private string _name = string.Empty;
    private string _selectedImagePath = string.Empty;
    private bool _hasSelectedImage;
    private string _plantingSeason = string.Empty;
    private string _harvestSeason = string.Empty;
    private string _maxSalinityText = string.Empty;
    private string _minWaterDepthText = string.Empty;
    private string _description = string.Empty;

    public CropsViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public ObservableCollection<CropInfo> CropsList { get; } = new();

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string SelectedImagePath
    {
        get => _selectedImagePath;
        set => SetProperty(ref _selectedImagePath, value);
    }

    public bool HasSelectedImage
    {
        get => _hasSelectedImage;
        set => SetProperty(ref _hasSelectedImage, value);
    }

    public string PlantingSeason
    {
        get => _plantingSeason;
        set => SetProperty(ref _plantingSeason, value);
    }

    public string HarvestSeason
    {
        get => _harvestSeason;
        set => SetProperty(ref _harvestSeason, value);
    }

    public string MaxSalinityText
    {
        get => _maxSalinityText;
        set => SetProperty(ref _maxSalinityText, value);
    }

    public string MinWaterDepthText
    {
        get => _minWaterDepthText;
        set => SetProperty(ref _minWaterDepthText, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public async Task LoadCropsAsync()
    {
        try
        {
            var list = await _databaseService.GetCropsAsync();
            CropsList.Clear();
            foreach (var item in list.OrderByDescending(c => c.Id))
            {
                CropsList.Add(item);
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Хатогӣ", $"Хатогӣ ҳангоми боркунии зироатҳо: {ex.Message}", "Хуб");
        }
    }

    [RelayCommand]
    private async Task PickImageAsync()
    {
        try
        {
            var photo = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions
            {
                Title = "Интихоби сурати зироат"
            });

            if (photo == null)
                return;

            string extension = Path.GetExtension(photo.FileName);
            if (string.IsNullOrWhiteSpace(extension))
                extension = ".jpg";

            string localFileName = $"crop_{Guid.NewGuid():N}{extension}";
            string localFilePath = Path.Combine(FileSystem.AppDataDirectory, localFileName);

            await using var sourceStream = await photo.OpenReadAsync();
            await using var localStream = File.OpenWrite(localFilePath);
            await sourceStream.CopyToAsync(localStream);

            SelectedImagePath = localFilePath;
            HasSelectedImage = true;
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Хатогӣ", $"Суратро интихоб кардан нашуд: {ex.Message}", "Хуб");
        }
    }

    [RelayCommand]
    private async Task SaveCropAsync()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            await Shell.Current.DisplayAlert("Хатогӣ", "Лутфан номи зироатро ворид кунед!", "Хуб");
            return;
        }

        double maxSalinity = 0;
        var normSalt = (MaxSalinityText ?? string.Empty).Trim().Replace(',', '.');
        if (!string.IsNullOrWhiteSpace(normSalt) &&
            (!double.TryParse(normSalt, NumberStyles.Any, CultureInfo.InvariantCulture, out maxSalinity) || maxSalinity < 0))
        {
            await Shell.Current.DisplayAlert("Хатогӣ", "Ҳадди шӯршавӣ бояд рақами дуруст бошад!", "Хуб");
            return;
        }

        double minDepth = 0;
        var normDepth = (MinWaterDepthText ?? string.Empty).Trim().Replace(',', '.');
        if (!string.IsNullOrWhiteSpace(normDepth) &&
            (!double.TryParse(normDepth, NumberStyles.Any, CultureInfo.InvariantCulture, out minDepth) || minDepth < 0))
        {
            await Shell.Current.DisplayAlert("Хатогӣ", "Чуқурии ҳадди ақали об бояд рақами дуруст бошад!", "Хуб");
            return;
        }

        try
        {
            var crop = new CropInfo
            {
                Name = Name.Trim(),
                ImageName = SelectedImagePath,
                PlantingSeason = (PlantingSeason ?? string.Empty).Trim(),
                HarvestSeason = (HarvestSeason ?? string.Empty).Trim(),
                MaxSalinityTolerance = maxSalinity,
                MinWaterDepth = minDepth,
                Description = (Description ?? string.Empty).Trim()
            };

            await _databaseService.SaveCropAsync(crop);
            await LoadCropsAsync();

            Name = string.Empty;
            SelectedImagePath = string.Empty;
            HasSelectedImage = false;
            PlantingSeason = string.Empty;
            HarvestSeason = string.Empty;
            MaxSalinityText = string.Empty;
            MinWaterDepthText = string.Empty;
            Description = string.Empty;

            await Shell.Current.DisplayAlert("Муваффақият", "Зироат бо муваффақият илова шуд!", "Хуб");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Хатогӣ", $"Хатогӣ ҳангоми сабти зироат: {ex.Message}", "Хуб");
        }
    }

    [RelayCommand]
    private async Task DeleteCropAsync(CropInfo? item)
    {
        if (item == null)
            return;

        bool confirm = await Shell.Current.DisplayAlert("Тасдиқ", $"Зироати «{item.Name}»-ро нест мекунед?", "Ҳа", "Не");
        if (!confirm)
            return;

        try
        {
            await _databaseService.DeleteCropAsync(item);
            CropsList.Remove(item);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Хатогӣ", $"Хатогӣ ҳангоми несткунӣ: {ex.Message}", "Хуб");
        }
    }
}