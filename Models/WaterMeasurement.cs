using SQLite;
using System;
using System.Collections.Generic;
using System.Text;

namespace Melaratsiya.Models
{
    public class WaterMeasurement
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }
        public string Well { get; set; } = string.Empty;        // Рақами чоҳ
        public DateTime Date { get; set; } = DateTime.Now;      // Сана
        public double Depth { get; set; }                       // Чуқурӣ (м)
        public string District { get; set; } = string.Empty;    // Ноҳия / хоҷагӣ
        public double? Salinity { get; set; }                   // Шӯршавӣ (dS/m)
        public string Note { get; set; } = string.Empty;
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
    }
}
