using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace SafeZone_Final_MVC.Models
{
    public class Parish
    {
        public int ParishId { get; set; }
        public string ParishName { get; set; }
        public string ParishType { get; set; } // Urbana/Rural
        public bool IsActive { get; set; }
    }
}