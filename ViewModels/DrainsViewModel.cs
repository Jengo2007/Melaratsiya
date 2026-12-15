using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Melaratsiya.Models;
using Melaratsiya.Services;

namespace Melaratsiya.ViewModels;

public partial class DrainsViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;

    public DrainsViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
        LoadDrainsCommand.Execute(null);
    }

    // --- Поля формы ---
    [ObservableProperty]
    private string drainName = string.Empty;

    [ObservableProperty]
    private string selectedType = "Кушода"; // Кушода, Пӯшида, Коллектор

    [ObservableProperty]
    private string lengthText = string.Empty;

    [ObservableProperty]
    private string depthText = string.Empty;

    [ObservableProperty]
    private string selectedCondition = "Хуб"; // Хуб, Қаноатбахш, Таъмирталаб, Корношоям

    [ObservableProperty]
    private DateTime cleanDate = DateTime.Today;

    [ObservableProperty]
    private string location = string.Empty;

    // Списки для выпадающих списков (Picker) в UI
    public List<string> DrainTypes { get; } = new() { "Кушода", "Пӯшида", "Коллектор" };
    public List<string> ConditionsList { get; } = new() { "Хуб", "Қаноатбахш", "Таъмирталаб", "Корношоям" };

    // Коллекция для отображения списка
    public ObservableCollection<DrainRecord> DrainsList { get; } = new();

    // --- Команда сохранения ---
    [RelayCommand]
    private async Task SaveDrainAsync()
    {
        if (string.IsNullOrWhiteSpace(DrainName) || string.IsNullOrWhiteSpace(LengthText))
        {
            await Shell.Current.DisplayAlert("Хатогӣ", "Лутфан номи заҳкаш ва дарозии онро пур кунед!", "Хуб");
            return;
        }

        var normalizedLength = (LengthText ?? string.Empty).Trim().Replace(',', '.');
        if (!double.TryParse(normalizedLength, NumberStyles.Any, CultureInfo.InvariantCulture, out double length) || length <= 0)
        {
            await Shell.Current.DisplayAlert("Хатогӣ", "Дарозӣ бояд рақами мусбат бошад!", "Хуб");
            return;
        }

        double? depth = null;
        var normalizedDepth = (DepthText ?? string.Empty).Trim().Replace(',', '.');
        if (!string.IsNullOrWhiteSpace(normalizedDepth))
        {
            if (!double.TryParse(normalizedDepth, NumberStyles.Any, CultureInfo.InvariantCulture, out double depthVal) || depthVal < 0)
            {
                await Shell.Current.DisplayAlert("Хатогӣ", "Умқ бояд рақами дуруст бошад!", "Хуб");
                return;
            }
            depth = depthVal;
        }

        try
        {
            var drain = new DrainRecord
            {
                Name = DrainName.Trim(),
                Type = SelectedType,
                Length = length,
                Depth = depth,
                Condition = SelectedCondition,
                CleanDate = CleanDate,
                Location = (Location ?? string.Empty).Trim()
            };

            await _databaseService.SaveDrainAsync(drain);
            await LoadDrainsAsync();

            // Очистка формы
            DrainName = string.Empty;
            LengthText = string.Empty;
            DepthText = string.Empty;
            Location = string.Empty;

            await Shell.Current.DisplayAlert("Муваффақият", "Заҳкаш бо муваффақият сабт шуд!", "Хуб");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Хатогӣ", $"Хатогӣ ҳангоми сабт: {ex.Message}", "Хуб");
        }
    }

    // --- Загрузка списка ---
    [RelayCommand]
    public async Task LoadDrainsAsync()
    {
        var list = await _databaseService.GetDrainsAsync();
        DrainsList.Clear();
        foreach (var item in list.OrderByDescending(x => x.Id))
        {
            DrainsList.Add(item);
        }
    }

    // --- Удаление заҳкаш ---
    [RelayCommand]
    private async Task DeleteDrainAsync(DrainRecord item)
    {
        if (item == null) return;

        bool confirm = await Shell.Current.DisplayAlert("Тасдиқ", "Ин заҳкашро нест мекунед?", "Ҳа", "Не");
        if (confirm)
        {
            await _databaseService.DeleteDrainAsync(item);
            DrainsList.Remove(item);
        }
    }
}