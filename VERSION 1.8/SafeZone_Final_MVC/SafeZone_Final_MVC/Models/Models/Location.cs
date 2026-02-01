using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace SafeZone_Final_MVC.Models.Models
{
    public class Location
    {
        public int LocationId { get; set; }
        public int ParishId { get; set; }
        public string Sector { get; set; }
        public string Address { get; set; }

        public virtual Parish Parish { get; set; }
    }
}