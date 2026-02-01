using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace SafeZone_Final_MVC.ViewModels
{
    public class LocationsIndexVM
    {
        public int LocationId { get; set; }
        public string ParishName { get; set; }
        public string Sector { get; set; }
        public string Address { get; set; }
    }
}
