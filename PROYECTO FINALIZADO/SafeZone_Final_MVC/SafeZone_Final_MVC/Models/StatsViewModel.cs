using System;
using System.Collections.Generic;

namespace SafeZone_Final_MVC.Models
{
    public class StatsViewModel
    {
        // Filtro
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }

        // KPIs
        public int Total { get; set; }

        // Gráficos
        public List<MonthCount> ByMonth { get; set; } = new List<MonthCount>();
        public List<LocationCount> TopLocations { get; set; } = new List<LocationCount>();
    }

    public class MonthCount
    {
        public string MonthLabel { get; set; } = "";   // Ej: "2026-01"
        public int Total { get; set; }
    }

    public class LocationCount
    {
        public string Sector { get; set; } = "";
        public int Total { get; set; }
    }
}
