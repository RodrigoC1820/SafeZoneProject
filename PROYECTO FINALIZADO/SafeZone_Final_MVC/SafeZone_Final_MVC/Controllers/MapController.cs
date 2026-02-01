using SafeZone_Final_MVC.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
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
            // Parroquias (Quito)
            ViewBag.Parishes = db.Parishes
                .Where(p => p.IsActive)
                .OrderBy(p => p.ParishName)
                .Select(p => new SelectListItem
                {
                    Value = p.ParishId.ToString(),
                    Text = p.ParishName
                })
                .ToList();

            // Categorías
            ViewBag.Categories = db.AlertCategories
                .Where(c => c.IsActive)
                .OrderBy(c => c.CategoryName)
                .Select(c => new SelectListItem
                {
                    Value = c.CategoryId.ToString(),
                    Text = c.CategoryName
                })
                .ToList();

            // Estados
            ViewBag.Statuses = db.AlertStatuses
                .Where(s => s.IsActive)
                .OrderBy(s => s.StatusName)
                .Select(s => new SelectListItem
                {
                    Value = s.StatusId.ToString(),
                    Text = s.StatusName
                })
                .ToList();

            return View();
        }

        // GET: /Map/Markers
        // Devuelve marcadores filtrados (máx 300)
        [HttpGet]
        public JsonResult Markers(int? parishId, string q, int? severity, int? categoryId, int? statusId, bool onlyGeo = true)
        {
            // Base: Alerts activas (no borradas)
            var query = db.Alerts
                .Where(a => !a.IsDeleted);

            if (severity.HasValue)
                query = query.Where(a => a.Severity == severity.Value);

            if (categoryId.HasValue)
                query = query.Where(a => a.CategoryId == categoryId.Value);

            if (statusId.HasValue)
                query = query.Where(a => a.StatusId == statusId.Value);

            // Join con Location (y Parish por ParishId en Locations)
            var joined = query
                .Join(db.Locations, a => a.LocationId, l => l.LocationId, (a, l) => new { a, l });

            if (parishId.HasValue)
                joined = joined.Where(x => x.l.ParishId == parishId.Value);

            if (onlyGeo)
                joined = joined.Where(x => x.l.Latitude != null && x.l.Longitude != null);

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                joined = joined.Where(x =>
                    x.a.Title.Contains(q) ||
                    x.a.Description.Contains(q) ||
                    x.l.Sector.Contains(q) ||
                    x.l.Address.Contains(q)
                );
            }

            // Traer ParishName sin depender de navegación Location.Parish
            var result = joined
                .Join(db.Parishes, x => x.l.ParishId, p => p.ParishId, (x, p) => new
                {
                    x.a.AlertId,
                    x.a.Title,
                    x.a.Severity,
                    Sector = x.l.Sector,
                    Address = x.l.Address,
                    Lat = x.l.Latitude,
                    Lng = x.l.Longitude,
                    ParishName = p.ParishName
                })
                .OrderByDescending(x => x.AlertId)
                .Take(300)
                .ToList();

            return Json(new
            {
                ok = true,
                total = result.Count,
                items = result.Select(x => new
                {
                    id = x.AlertId,
                    title = x.Title,
                    severity = x.Severity,
                    sector = x.Sector,
                    address = x.Address,
                    parish = x.ParishName,
                    lat = x.Lat,
                    lng = x.Lng
                })
            }, JsonRequestBehavior.AllowGet);
        }
    }
}
