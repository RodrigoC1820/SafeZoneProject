using System;

namespace SafeZone_Final_MVC.Models.ViewModels
{
    public class AlertDetailsVM
    {
        public int AlertId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public byte Severity { get; set; }
        public DateTime? OccurredAt { get; set; }
        public DateTime CreatedAt { get; set; }

        public string CategoryName { get; set; }
        public string StatusName { get; set; }

        public int LocationId { get; set; }
        public string Sector { get; set; }
        public string ParishName { get; set; }
    }

    public class RiskApiResponse
    {
        public string sector { get; set; }
        public bool esRiesgosa { get; set; }
        public string nivelRiesgo { get; set; }
        public string recomendacion { get; set; }
    }
}
