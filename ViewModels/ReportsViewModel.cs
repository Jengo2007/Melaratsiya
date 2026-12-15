using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using CommunityToolkit.Mvvm.Input;
using Melaratsiya.Services;

namespace Melaratsiya.ViewModels;

public record ReportTableRow(
    string Col1,
    string Col2,
    string Col3,
    string Col4
);

public partial class ReportsViewModel : INotifyPropertyChanged
{
    private readonly DatabaseService _databaseService;
    private string _summaryText = "Маълумот бор карда мешавад...";
    private string _activeTableTitle = "Ҷадвали ченкуниҳои об";
    private string _activeSection = "Water";
    private bool _isTableEmpty;

    public ReportsViewModel(DatabaseService databaseService)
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

    public ObservableCollection<ReportTableRow> TableRows { get; } = new();

    public string SummaryText
    {
        get => _summaryText;
        set => SetProperty(ref _summaryText, value);
    }

    public string ActiveTableTitle
    {
        get => _activeTableTitle;
        set => SetProperty(ref _activeTableTitle, value);
    }

    public bool IsTableEmpty
    {
        get => _isTableEmpty;
        set => SetProperty(ref _isTableEmpty, value);
    }

    // Цвета кнопок для подсветки активной таблицы
    public Color WaterBtnColor => _activeSection == "Water" ? Color.FromArgb("#174d3b") : Color.FromArgb("#61756d");
    public Color DrainsBtnColor => _activeSection == "Drains" ? Color.FromArgb("#174d3b") : Color.FromArgb("#61756d");
    public Color CropsBtnColor => _activeSection == "Crops" ? Color.FromArgb("#174d3b") : Color.FromArgb("#61756d");

    public async Task LoadSummaryAsync()
    {
        try
        {
            var measurements = await _databaseService.GetMeasurementsAsync();
            var drains = await _databaseService.GetDrainsAsync();
            var crops = await _databaseService.GetCropsAsync();

            if (measurements.Count == 0 && drains.Count == 0 && crops.Count == 0)
            {
                SummaryText = "Дар база ҳоло сабт нест (0 ченкунӣ, 0 заҳкаш, 0 зироат).";
            }
            else
            {
                double avgDepth = measurements.Count > 0 ? measurements.Average(m => m.Depth) : 0;
                double maxSalinity = measurements.Count > 0 ? measurements.Max(m => m.Salinity ?? 0) : 0;

                SummaryText = string.Format(
                    CultureInfo.InvariantCulture,
                    "Об: {0} | Заҳкашҳо: {1} | Зироатҳо: {2}\nЧуқурии миёна: {3:F2} м | Ҳадди аксари шӯршавӣ: {4:F2} dS/m",
                    measurements.Count,
                    drains.Count,
                    crops.Count,
                    avgDepth,
                    maxSalinity);
            }

            // Обновляем текущую открытую таблицу
            if (_activeSection == "Drains")
                await ShowDrainsTableAsync();
            else if (_activeSection == "Crops")
                await ShowCropsTableAsync();
            else
                await ShowWaterTableAsync();
        }
        catch (Exception ex)
        {
            SummaryText = $"Хатогӣ ҳангоми ҳисоб: {ex.Message}";
        }
    }

    private void SetActiveSection(string section)
    {
        _activeSection = section;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(WaterBtnColor)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DrainsBtnColor)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CropsBtnColor)));
    }

    [RelayCommand]
    private async Task ShowWaterTableAsync()
    {
        SetActiveSection("Water");
        ActiveTableTitle = "Ҷадвали ченкуниҳои об";

        var list = await _databaseService.GetMeasurementsAsync();
        TableRows.Clear();

        foreach (var m in list.OrderByDescending(x => x.Date))
        {
            TableRows.Add(new ReportTableRow(
                $"Чоҳ: {m.Well}",
                $"{m.Date:dd.MM.yyyy}",
                $"Чуқурӣ: {m.Depth:F2} м | EC: {(m.Salinity ?? 0):F2}",
                string.IsNullOrWhiteSpace(m.District) ? "—" : m.District
            ));
        }

        IsTableEmpty = TableRows.Count == 0;
    }

    [RelayCommand]
    private async Task ShowDrainsTableAsync()
    {
        SetActiveSection("Drains");
        ActiveTableTitle = "Ҷадвали заҳкашҳо";

        var list = await _databaseService.GetDrainsAsync();
        TableRows.Clear();

        foreach (var d in list.OrderByDescending(x => x.Id))
        {
            TableRows.Add(new ReportTableRow(
                d.Name,
                d.Type,
                $"Дарозӣ: {d.Length:F1} м",
                d.Condition
            ));
        }

        IsTableEmpty = TableRows.Count == 0;
    }

    [RelayCommand]
    private async Task ShowCropsTableAsync()
    {
        SetActiveSection("Crops");
        ActiveTableTitle = "Ҷадвали зироатҳо";

        var list = await _databaseService.GetCropsAsync();
        TableRows.Clear();

        foreach (var c in list.OrderByDescending(x => x.Id))
        {
            TableRows.Add(new ReportTableRow(
                c.Name,
                string.IsNullOrWhiteSpace(c.PlantingSeason) ? "Мавсим номаълум" : $"Кишт: {c.PlantingSeason}",
                $"EC ≤ {c.MaxSalinityTolerance:F1} dS/m",
                $"Об ≥ {c.MinWaterDepth:F1} м"
            ));
        }

        IsTableEmpty = TableRows.Count == 0;
    }

    [RelayCommand]
    private async Task SeedDemoDataAsync()
    {
        try
        {
            await _databaseService.SeedDemoDataAsync();
            await LoadSummaryAsync();
            await Shell.Current.DisplayAlert("Муваффақият", "Маълумоти намунавӣ ба база илова шуданд.", "Хуб");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Хатогӣ", $"Хатогӣ ҳангоми иловаи намуна: {ex.Message}", "Хуб");
        }
    }

    [RelayCommand]
    private async Task ExportDataAsync()
    {
        try
        {
            var measurements = await _databaseService.GetMeasurementsAsync();
            var drains = await _databaseService.GetDrainsAsync();
            var crops = await _databaseService.GetCropsAsync();

            var sb = new StringBuilder();
            sb.AppendLine("ҲИСОБОТИ МОНИТОРИНГИ МЕЛИОРАТИВӢ");
            sb.AppendLine($"Санаи таҳия: {DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine("----------------------------------------");
            sb.AppendLine($"Шумораи ченкуниҳои об: {measurements.Count}");

            if (measurements.Count > 0)
            {
                double avgDepth = measurements.Average(m => m.Depth);
                double maxSalinity = measurements.Max(m => m.Salinity ?? 0);
                sb.AppendLine(CultureInfo.InvariantCulture, $"Чуқурии миёнаи об: {avgDepth:F2} м");
                sb.AppendLine(CultureInfo.InvariantCulture, $"Ҳадди аксари шӯршавӣ: {maxSalinity:F2} dS/m");
                sb.AppendLine();
                sb.AppendLine("Охирин ченкуниҳо:");
                foreach (var m in measurements.TakeLast(10))
                {
                    sb.AppendLine(CultureInfo.InvariantCulture,
                        $"• {m.Date:yyyy-MM-dd} | Чоҳ: {m.Well} | Чуқурӣ: {m.Depth:F2} м | EC: {(m.Salinity ?? 0):F2} | {m.District}");
                }
            }

            sb.AppendLine();
            sb.AppendLine($"Шумораи заҳкашҳо: {drains.Count}");
            foreach (var d in drains.TakeLast(10))
            {
                sb.AppendLine(CultureInfo.InvariantCulture,
                    $"• {d.Name} ({d.Type}) | Дарозӣ: {d.Length:F1} м | Ҳолат: {d.Condition}");
            }

            sb.AppendLine();
            sb.AppendLine($"Шумораи зироатҳо: {crops.Count}");
            foreach (var c in crops.TakeLast(10))
            {
                sb.AppendLine(CultureInfo.InvariantCulture,
                    $"• {c.Name} | Кишт: {c.PlantingSeason} | EC ≤ {c.MaxSalinityTolerance:F1} | Об ≥ {c.MinWaterDepth:F1} м");
            }

            string fileName = $"melaratsiya_report_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
            string filePath = Path.Combine(FileSystem.CacheDirectory, fileName);
            await File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8);

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Содироти ҳисобот",
                File = new ShareFile(filePath)
            });
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Хатогӣ", $"Хатогӣ ҳангоми содирот: {ex.Message}", "Хуб");
        }
    }

    [RelayCommand]
    private async Task ClearAllDataAsync()
    {
        try
        {
            bool confirm = await Shell.Current.DisplayAlert(
                "Огоҳӣ",
                "Оё шумо мутмаин ҳастед, ки ҳамаи маълумоти ченкунӣ ва заҳкашҳоро нест кардан мехоҳед?",
                "Ҳа",
                "Не");

            if (!confirm)
                return;

            await _databaseService.ClearAllMonitoringDataAsync();
            await LoadSummaryAsync();
            await Shell.Current.DisplayAlert("Муваффақият", "Ҳамаи маълумот аз базаи маҳаллӣ тоза карда шуд.", "Хуб");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Хатогӣ", $"Хатогӣ ҳангоми тозакунӣ: {ex.Message}", "Хуб");
        }
    }
}