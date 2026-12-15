using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Melaratsiya.Models;
using Melaratsiya.Services;

namespace Melaratsiya.ViewModels;

public partial class WaterViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;
    private readonly AgronomyAdvisorService _advisorService;
    private List<WaterMeasurement> _allMeasurements = new();

    public WaterViewModel(DatabaseService databaseService, AgronomyAdvisorService advisorService)
    {
        _databaseService = databaseService;
        _advisorService = advisorService;
    }

    public ObservableCollection<WaterMeasurement> MeasurementsList { get; } = new();
    public ObservableCollection<CropInfo> AvailableCrops { get; } = new();

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private CropInfo? _selectedCrop;

    [ObservableProperty]
    private string _well = string.Empty;

    [ObservableProperty]
    private DateTime _measurementDate = DateTime.Today;

    [ObservableProperty]
    private string _depthText = string.Empty;

    [ObservableProperty]
    private string _district = string.Empty;

    [ObservableProperty]
    private string _salinityText = string.Empty;

    [ObservableProperty]
    private string _note = string.Empty;

    [ObservableProperty]
    private bool _hasAdvisorVerdict;

    [ObservableProperty]
    private string _advisorTitle = string.Empty;

    [ObservableProperty]
    private string _advisorRecommendation = string.Empty;

    [ObservableProperty]
    private Color _advisorBadgeColor = Color.FromArgb("#23684f");

    partial void OnSearchQueryChanged(string value)
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var query = (SearchQuery ?? string.Empty).Trim();

        IEnumerable<WaterMeasurement> filtered = _allMeasurements;
        if (!string.IsNullOrWhiteSpace(query))
        {
            filtered = filtered.Where(m =>
                (!string.IsNullOrWhiteSpace(m.Well) && m.Well.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(m.District) && m.District.Contains(query, StringComparison.OrdinalIgnoreCase)));
        }

        MeasurementsList.Clear();
        foreach (var item in filtered.OrderByDescending(m => m.Date))
        {
            MeasurementsList.Add(item);
        }
    }

    public async Task LoadDataAsync()
    {
        try
        {
            _allMeasurements = await _databaseService.GetMeasurementsAsync();
            ApplyFilter();

            int? previouslySelectedCropId = SelectedCrop?.Id;
            var crops = await _databaseService.GetCropsAsync();

            AvailableCrops.Clear();
            foreach (var crop in crops)
            {
                AvailableCrops.Add(crop);
            }

            if (previouslySelectedCropId.HasValue)
            {
                SelectedCrop = AvailableCrops.FirstOrDefault(c => c.Id == previouslySelectedCropId.Value);
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Хатогӣ", $"Хатогӣ ҳангоми боркунӣ: {ex.Message}", "Хуб");
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Well))
        {
            await Shell.Current.DisplayAlert("Хатогӣ", "Рақами чоҳро ворид кунед!", "Хуб");
            return;
        }

        var normalizedDepth = (DepthText ?? string.Empty).Trim().Replace(',', '.');
        if (!double.TryParse(normalizedDepth, NumberStyles.Any, CultureInfo.InvariantCulture, out double depth) || depth < 0)
        {
            await Shell.Current.DisplayAlert("Хатогӣ", "Чуқурии об бояд рақами дуруст бошад!", "Хуб");
            return;
        }

        double? salinity = null;
        var normalizedSalinity = (SalinityText ?? string.Empty).Trim().Replace(',', '.');
        if (!string.IsNullOrWhiteSpace(normalizedSalinity))
        {
            if (!double.TryParse(normalizedSalinity, NumberStyles.Any, CultureInfo.InvariantCulture, out double parsedSalinity) || parsedSalinity < 0)
            {
                await Shell.Current.DisplayAlert("Хатогӣ", "Шӯршавӣ бояд рақами дуруст бошад!", "Хуб");
                return;
            }
            salinity = parsedSalinity;
        }

        try
        {
            var record = new WaterMeasurement
            {
                Well = Well.Trim(),
                Date = MeasurementDate,
                Depth = depth,
                District = (District ?? string.Empty).Trim(),
                Salinity = salinity ?? 0,
                Note = (Note ?? string.Empty).Trim()
            };

            await _databaseService.SaveMeasurementAsync(record);

            _allMeasurements = await _databaseService.GetMeasurementsAsync();
            ApplyFilter();

            var verdict = _advisorService.AnalyzeWater(depth, salinity);
            HasAdvisorVerdict = true;
            AdvisorTitle = verdict.StatusTitle;
            AdvisorBadgeColor = Color.FromArgb(verdict.BadgeColor);

            string recommendation = verdict.Recommendation;

            if (SelectedCrop != null)
            {
                double currentSalinity = salinity ?? 0;
                recommendation += $"\n🌱 Зироат: {SelectedCrop.Name}";

                if (SelectedCrop.MaxSalinityTolerance > 0)
                {
                    if (currentSalinity > SelectedCrop.MaxSalinityTolerance)
                    {
                        recommendation += $"\n⚠️ Шӯршавӣ ({currentSalinity:F2} dS/m) аз меъёри таҳаммулпазири {SelectedCrop.Name} ({SelectedCrop.MaxSalinityTolerance:F2} dS/m) зиёд аст!";
                        AdvisorBadgeColor = Color.FromArgb("#b5483a");
                    }
                    else
                    {
                        recommendation += $"\n✅ Шӯршавӣ дар ҳудуди меъёри {SelectedCrop.Name} (≤ {SelectedCrop.MaxSalinityTolerance:F2} dS/m) аст.";
                    }
                }

                if (SelectedCrop.MinWaterDepth > 0)
                {
                    if (depth < SelectedCrop.MinWaterDepth)
                    {
                        recommendation += $"\n⚠️ Чуқурии об ({depth:F2} м) барои {SelectedCrop.Name} нокифоя аст (ҳадди ақал {SelectedCrop.MinWaterDepth:F2} м).";
                        AdvisorBadgeColor = Color.FromArgb("#b5483a");
                    }
                    else
                    {
                        recommendation += $"\n✅ Чуқурии об барои решаи {SelectedCrop.Name} мувофиқ аст (≥ {SelectedCrop.MinWaterDepth:F2} м).";
                    }
                }
            }

            AdvisorRecommendation = recommendation;

            Well = string.Empty;
            DepthText = string.Empty;
            SalinityText = string.Empty;
            Note = string.Empty;
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Хатогӣ", $"Хатогӣ ҳангоми сабт: {ex.Message}", "Хуб");
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(WaterMeasurement? item)
    {
        if (item == null)
            return;

        try
        {
            await _databaseService.DeleteMeasurementAsync(item);
            _allMeasurements.RemoveAll(m => m.Id == item.Id);
            MeasurementsList.Remove(item);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Хатогӣ", $"Хатогӣ ҳангоми несткунӣ: {ex.Message}", "Хуб");
        }
    }
}