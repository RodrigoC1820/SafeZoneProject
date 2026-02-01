using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace SafeZone_Final_MVC.Models
{
    public class RiskApiResult
    {
        public string level { get; set; }      // "BAJO" / "MEDIO" / "ALTO"
        public int score { get; set; }         // 0-100 (si tu API lo da)
        public string message { get; set; }    // texto corto
        public string source { get; set; }     // "microservicio"
    }
}
