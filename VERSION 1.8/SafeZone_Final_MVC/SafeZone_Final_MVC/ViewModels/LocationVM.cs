using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace SafeZone_Final_MVC.Models.ViewModels
{
    public class LocationVM
    {
        public int LocationId { get; set; }
        public string ParishName { get; set; }
        public string Sector { get; set; }
        public string Address { get; set; }
    }
}
