using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using SafeZone_Final_MVC.Models;

namespace SafeZone_Final_MVC.Controllers
{
    public class StatsController : Controller
    {
        private SafeZoneDB_Quito_2026Entities db = new SafeZoneDB_Quito_2026Entities();

        // GET: /Stats
        public ActionResult Index(string from = null, string to = null)
        {
            // Defaults: mes actual
            var today = DateTime.Today;
            var firstDay = new DateTime(today.Year, today.Month, 1);

            ViewBag.From = string.IsNullOrWhiteSpace(from) ? firstDay.ToString("yyyy-MM-dd") : from;
            ViewBag.To = string.IsNullOrWhiteSpace(to) ? today.ToString("yyyy-MM-dd") : to;

            return View();
        }

        // GET: /Stats/AlertsByMonth?from=2026-01-01&to=2026-01-31
        public JsonResult AlertsByMonth(string from, string to)
        {
            try
            {
                var range = ParseRange(from, to);

                var query = db.Alerts
                    .Where(a => a.IsDeleted == false
                        && a.CreatedAt >= range.From
                        && a.CreatedAt < range.ToExclusive);

                // Agrupa por Año y Mes (EF lo traduce a SQL)
                var grouped = query
                    .GroupBy(a => new { Y = a.CreatedAt.Year, M = a.CreatedAt.Month })
                    .Select(g => new { g.Key.Y, g.Key.M, Count = g.Count() })
                    .OrderBy(x => x.Y).ThenBy(x => x.M)
                    .ToList();

                // Formateo YA FUERA de EF
                var labels = grouped.Select(x => $"{x.Y}-{x.M:00}").ToArray();
                var values = grouped.Select(x => x.Count).ToArray();

                return Json(new { labels, values }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // GET: /Stats/TopLocations?from=2026-01-01&to=2026-01-31
        public JsonResult TopLocations(string from, string to)
        {
            try
            {
                var range = ParseRange(from, to);

                var query = db.Alerts
                    .Include(a => a.Locations)
                    .Where(a => a.IsDeleted == false
                        && a.CreatedAt >= range.From
                        && a.CreatedAt < range.ToExclusive
                        && a.Locations != null);

                var grouped = query
                    .GroupBy(a => a.Locations.Sector)
                    .Select(g => new { Sector = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .Take(5)
                    .ToList();

                var labels = grouped.Select(x => x.Sector).ToArray();
                var values = grouped.Select(x => x.Count).ToArray();

                return Json(new { labels, values }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // Helpers
        private (DateTime From, DateTime ToExclusive) ParseRange(string from, string to)
        {
            // Espera yyyy-MM-dd del <input type="date">
            DateTime fromDt, toDt;

            if (!DateTime.TryParse(from, out fromDt))
                fromDt = DateTime.Today.AddDays(-30);

            if (!DateTime.TryParse(to, out toDt))
                toDt = DateTime.Today;

            fromDt = fromDt.Date;
            // ToExclusive = día siguiente (para incluir todo el "to" hasta 23:59:59)
            var toExclusive = toDt.Date.AddDays(1);

            return (fromDt, toExclusive);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
