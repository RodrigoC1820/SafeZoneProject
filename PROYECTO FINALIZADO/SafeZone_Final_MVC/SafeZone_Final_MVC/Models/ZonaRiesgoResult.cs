using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace SafeZone_Final_MVC.Models.Models
{
    public class ZonaRiesgoResult
    {
        public string sector { get; set; }
        public bool esRiesgosa { get; set; }
        public string nivelRiesgo { get; set; }
        public string recomendacion { get; set; }
    }
}
