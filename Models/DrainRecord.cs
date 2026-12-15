using SQLite;
using System;
using System.Collections.Generic;
using System.Text;

namespace Melaratsiya.Models
{
    public class DrainRecord
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;        // Рақам / номи заҳкаш
        public string Type { get; set; } = "Кушода";            // Навъи заҳкаш (Кушода, Пӯшида, Коллектор)
        public double Length { get; set; }                      // Дарозӣ (м)
        public double? Depth { get; set; }                      // Умқ (м)
        public string Condition { get; set; } = "Хуб";          // Ҳолати техникӣ (Хуб, Қаноатбахш, Таъмирталаб...)
        public DateTime? CleanDate { get; set; }                // Санаи охирини тозакунӣ
        public string Location { get; set; } = string.Empty;    // Ҷойгиршавӣ / эзоҳ
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
    }
}
