using SafeZone_Final_MVC.Models;
using SafeZone_Final_MVC.Models.Models; // ajusta si tu namespace es otro
using System.Linq;
using System.Web.Mvc;

namespace SafeZone_Final_MVC.Controllers
{
    [Authorize]
    public class MapController : Controller
    {
        private readonly SafeZoneDB_Quito_2026Entities db = new SafeZoneDB_Quito_2026Entities();

        // GET: /Map/Index
        public ActionResult Index()
        {
            return View();
        }

        // GET: /Map/LocationsData
        public JsonResult LocationsData()
        {
            // NO uses l.Parish (porque no existe en tu modelo)
            var data = (from l in db.Locations
                        join p in db.Parishes on l.ParishId equals p.ParishId
                        where l.IsActive == true
                              && l.Latitude != null
                              && l.Longitude != null
                        orderby p.ParishName, l.Sector
                        select new
                        {
                            id = l.LocationId,
                            parish = p.ParishName,
                            sector = l.Sector,
                            address = l.Address,
                            lat = l.Latitude,
                            lng = l.Longitude
                        }).ToList();

            return Json(data, JsonRequestBehavior.AllowGet);
        }
    }
}
