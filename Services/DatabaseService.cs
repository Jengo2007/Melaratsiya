using SQLite;
using Melaratsiya.Models;

namespace Melaratsiya.Services;

public class DatabaseService
{
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _database;

    private async Task InitAsync()
    {
        if (_database != null)
            return;

        await _initLock.WaitAsync();
        try
        {
            if (_database != null)
                return;

            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "soil_monitoring.db3");
            var connection = new SQLiteAsyncConnection(dbPath);

            await connection.CreateTableAsync<WaterMeasurement>();
            await connection.CreateTableAsync<DrainRecord>();
            await connection.CreateTableAsync<CropInfo>();

            _database = connection;
        }
        finally
        {
            _initLock.Release();
        }
    }

    // --- Методы для воды (Ченкунии об) ---
    public async Task<List<WaterMeasurement>> GetMeasurementsAsync()
    {
        await InitAsync();
        return await _database!.Table<WaterMeasurement>().ToListAsync();
    }

    public async Task<int> SaveMeasurementAsync(WaterMeasurement item)
    {
        await InitAsync();
        return await _database!.InsertAsync(item);
    }

    public async Task<int> DeleteMeasurementAsync(WaterMeasurement item)
    {
        await InitAsync();
        return await _database!.DeleteAsync(item);
    }

    // --- Методы для заҳкашҳо ---
    public async Task<List<DrainRecord>> GetDrainsAsync()
    {
        await InitAsync();
        return await _database!.Table<DrainRecord>().ToListAsync();
    }

    public async Task<int> SaveDrainAsync(DrainRecord item)
    {
        await InitAsync();
        return await _database!.InsertAsync(item);
    }

    public async Task<int> DeleteDrainAsync(DrainRecord item)
    {
        await InitAsync();
        return await _database!.DeleteAsync(item);
    }

    // --- Методы для культур (Зироатҳо) ---
    public async Task<List<CropInfo>> GetCropsAsync()
    {
        await InitAsync();
        return await _database!.Table<CropInfo>().ToListAsync();
    }

    public async Task<int> SaveCropAsync(CropInfo item)
    {
        await InitAsync();
        return item.Id == 0
            ? await _database!.InsertAsync(item)
            : await _database!.UpdateAsync(item);
    }

    public async Task<int> DeleteCropAsync(CropInfo item)
    {
        await InitAsync();
        return await _database!.DeleteAsync(item);
    }

    // --- Очистка данных мониторинга (для раздела Ҳисобот) ---
    public async Task ClearAllMonitoringDataAsync()
    {
        await InitAsync();
        await _database!.DeleteAllAsync<WaterMeasurement>();
        await _database!.DeleteAllAsync<DrainRecord>();
        await _database!.DeleteAllAsync<CropInfo>();
    }

    // --- Заполнение демонстрационных данных (только 1 раз или при force = true) ---
    public async Task SeedDemoDataAsync(bool force = false)
    {
        await InitAsync();

        const string seededKey = "melaratsiya_demo_seeded_v1";
        if (!force && Preferences.Default.Get(seededKey, false))
            return;

        var existingWater = await _database!.Table<WaterMeasurement>().CountAsync();
        if (existingWater == 0)
        {
            var demoMeasurements = new List<WaterMeasurement>
            {
                new()
                {
                    Well = "ЧМ-01",
                    Date = DateTime.Today.AddDays(-5),
                    Depth = 1.25,
                    District = "Вахш",
                    Salinity = 4.6,
                    Note = "Назди канали асосӣ, шӯршавии баланд"
                },
                new()
                {
                    Well = "ЧМ-04",
                    Date = DateTime.Today.AddDays(-2),
                    Depth = 1.85,
                    District = "Ҷалолиддини Балхӣ",
                    Salinity = 2.4,
                    Note = "Пас аз обёрии якум"
                },
                new()
                {
                    Well = "ЧМ-09",
                    Date = DateTime.Today,
                    Depth = 2.30,
                    District = "Ҳисор",
                    Salinity = 1.1,
                    Note = "Ҳолати муътадил"
                }
            };
            await _database.InsertAllAsync(demoMeasurements);
        }

        var existingDrains = await _database.Table<DrainRecord>().CountAsync();
        if (existingDrains == 0)
        {
            var demoDrains = new List<DrainRecord>
            {
                new()
                {
                    Name = "ЗК-12 (Вахш)",
                    Type = "Кушода",
                    Length = 1250,
                    Condition = "Тозакунӣ лозим аст"
                },
                new()
                {
                    Name = "ЗП-03 (Ҳисор)",
                    Type = "Пӯшида",
                    Length = 840,
                    Condition = "Хуб"
                }
            };
            await _database.InsertAllAsync(demoDrains);
        }

        var existingCrops = await _database.Table<CropInfo>().CountAsync();
        if (existingCrops == 0)
        {
            var demoCrops = new List<CropInfo>
            {
                new()
                {
                    Name = "Пахта",
                    PlantingSeason = "Апрел",
                    HarvestSeason = "Сентябр – Октябр",
                    MaxSalinityTolerance = 4.0,
                    MinWaterDepth = 1.8,
                    Description = "Зироати асосии техникӣ, ба шӯрии миёна тобовар аст."
                },
                new()
                {
                    Name = "Гандум",
                    PlantingSeason = "Октябр – Ноябр",
                    HarvestSeason = "Июн",
                    MaxSalinityTolerance = 3.0,
                    MinWaterDepth = 1.5,
                    Description = "Зироати ғалладонагӣ, сатҳи баланди обҳои зеризаминиро дӯст намедорад."
                },
                new()
                {
                    Name = "Юнучқа",
                    PlantingSeason = "Март – Апрел",
                    HarvestSeason = "Май – Сентябр",
                    MaxSalinityTolerance = 2.5,
                    MinWaterDepth = 1.6,
                    Description = "Зироати хӯроки чорво, ба беҳтар шудани сохтори хок мусоидат мекунад."
                }
            };
            await _database.InsertAllAsync(demoCrops);
        }

        Preferences.Default.Set(seededKey, true);
    }
}