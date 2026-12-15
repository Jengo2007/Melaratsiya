    using SQLite;
using System;
using System.Collections.Generic;
using System.Text;

namespace Melaratsiya.Models
{
    public class CropInfo
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;            // Номи зироат (Пахта, Гандум...)
        public string ImageName { get; set; } = string.Empty;       // Сурати растанӣ
        public string PlantingSeason { get; set; } = string.Empty;  // Мавсими кишт
        public string HarvestSeason { get; set; } = string.Empty;   // Мавсими ҷамъоварӣ
        public string Description { get; set; } = string.Empty;     // Тавсиф ва тавсияҳо

        // Пороги для офлайн-анализа (экспертной системы):
        public double MaxSalinityTolerance { get; set; }            // Макс. допустимая солёность (dS/m)
        public double MinWaterDepth { get; set; }                   // Мин. глубина грунтовых вод (м)
    }
}
