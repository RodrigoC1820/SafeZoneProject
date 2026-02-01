using SafeZone_Final_MVC.Models;
using SafeZone_Final_MVC.Models.Models; // ajusta si tu namespace es otro
using System.Linq;
using System.Web.Mvc;

namespace SafeZone_Final_MVC.Controllers
{
    [Authorize]
    public class LocationsController : Controller
    {
        private readonly SafeZoneDB_Quito_2026Entities db = new SafeZoneDB_Quito_2026Entities();

        // GET: /Locations/Index
        public ActionResult Index()
        {
            // JOIN para traer ParishName
            var data = (from l in db.Locations
                        join p in db.Parishes on l.ParishId equals p.ParishId
                        where l.IsActive == true
                        orderby p.ParishName, l.Sector
                        select new LocationRowVM
                        {
                            LocationId = l.LocationId,
                            ParishName = p.ParishName,
                            Sector = l.Sector,
                            Address = l.Address,
                            Latitude = l.Latitude,
                            Longitude = l.Longitude
                        }).ToList();

            return View(data);
        }

        [Authorize(Roles = "Admin,Moderador")]
        public ActionResult Create()
        {
            LoadParishesDropDown();
            return View(new LocationEditVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderador")]
        public ActionResult Create(LocationEditVM vm)
        {
            if (!ModelState.IsValid)
            {
                LoadParishesDropDown(vm.ParishId);
                return View(vm);
            }

            var entity = new Locations
            {
                ParishId = vm.ParishId,
                Sector = vm.Sector,
                Address = vm.Address,
                Latitude = vm.Latitude,
                Longitude = vm.Longitude,
                IsActive = true
            };

            db.Locations.Add(entity);
            db.SaveChanges();

            return RedirectToAction("Index");
        }

        [Authorize(Roles = "Admin,Moderador")]
        public ActionResult Edit(int id)
        {
            var l = db.Locations.Find(id);
            if (l == null) return HttpNotFound();

            var vm = new LocationEditVM
            {
                LocationId = l.LocationId,
                ParishId = l.ParishId,
                Sector = l.Sector,
                Address = l.Address,
                Latitude = l.Latitude,
                Longitude = l.Longitude
            };

            LoadParishesDropDown(vm.ParishId);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderador")]
        public ActionResult Edit(LocationEditVM vm)
        {
            if (!ModelState.IsValid)
            {
                LoadParishesDropDown(vm.ParishId);
                return View(vm);
            }

            var l = db.Locations.Find(vm.LocationId);
            if (l == null) return HttpNotFound();

            l.ParishId = vm.ParishId;
            l.Sector = vm.Sector;
            l.Address = vm.Address;
            l.Latitude = vm.Latitude;
            l.Longitude = vm.Longitude;

            db.SaveChanges();
            return RedirectToAction("Index");
        }

        private void LoadParishesDropDown(int? selected = null)
        {
            var list = db.Parishes
                .Where(p => p.IsActive == true)
                .OrderBy(p => p.ParishName)
                .Select(p => new { p.ParishId, p.ParishName })
                .ToList();

            ViewBag.ParishId = new SelectList(list, "ParishId", "ParishName", selected);
        }
    }

    // ViewModels (en el mismo archivo para NO crear más archivos)
    public class LocationRowVM
    {
        public int LocationId { get; set; }
        public string ParishName { get; set; }
        public string Sector { get; set; }
        public string Address { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
    }

    public class LocationEditVM
    {
        public int LocationId { get; set; }
        public int ParishId { get; set; }
        public string Sector { get; set; }
        public string Address { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
    }
}
