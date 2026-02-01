using SafeZone_Final_MVC.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.SqlServer;
using System.Linq;
using System.Web.Mvc;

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

        // =====================================================
        // 1) Alertas por Mes
        // GET: /Stats/AlertsByMonth?from=2026-01-01&to=2026-01-31
        // =====================================================
        [HttpGet]
        public JsonResult AlertsByMonth(string from, string to)
        {
            try
            {
                var range = ParseRange(from, to);

                var query = db.Alerts
                    .Where(a => a.IsDeleted == false
                        && (a.OccurredAt ?? a.CreatedAt) >= range.From
                        && (a.OccurredAt ?? a.CreatedAt) < range.ToExclusive);

                var grouped = query
                    .GroupBy(a => new
                    {
                        Y = SqlFunctions.DatePart("year", (a.OccurredAt ?? a.CreatedAt)),
                        M = SqlFunctions.DatePart("month", (a.OccurredAt ?? a.CreatedAt))
                    })
                    .Select(g => new
                    {
                        Y = g.Key.Y.Value,
                        M = g.Key.M.Value,
                        Count = g.Count()
                    })
                    .OrderBy(x => x.Y).ThenBy(x => x.M)
                    .ToList();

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

        // =====================================================
        // 2) Top 5 Ubicaciones
        // GET: /Stats/TopLocations?from=2026-01-01&to=2026-01-31
        // =====================================================
        [HttpGet]
        public JsonResult TopLocations(string from, string to)
        {
            try
            {
                var range = ParseRange(from, to);

                var query = db.Alerts
                    .Include(a => a.Locations)
                    .Where(a => a.IsDeleted == false
                        && (a.OccurredAt ?? a.CreatedAt) >= range.From
                        && (a.OccurredAt ?? a.CreatedAt) < range.ToExclusive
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

        // =====================================================
        // 3) Alertas por Año (barra)
        // GET: /Stats/AlertsByYear?from=2026-01-01&to=2026-12-31
        // =====================================================
        [HttpGet]
        public JsonResult AlertsByYear(string from, string to)
        {
            try
            {
                var range = ParseRange(from, to);

                var query = db.Alerts
                    .Where(a => a.IsDeleted == false
                        && (a.OccurredAt ?? a.CreatedAt) >= range.From
                        && (a.OccurredAt ?? a.CreatedAt) < range.ToExclusive);

                var grouped = query
                    .GroupBy(a => SqlFunctions.DatePart("year", (a.OccurredAt ?? a.CreatedAt)))
                    .Select(g => new
                    {
                        Year = g.Key.Value,
                        Count = g.Count()
                    })
                    .OrderBy(x => x.Year)
                    .ToList();

                return Json(new
                {
                    labels = grouped.Select(x => x.Year.ToString()).ToArray(),
                    values = grouped.Select(x => x.Count).ToArray()
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // =====================================================
        // 4) Alertas por Año y Categoría (multi-series)
        // GET: /Stats/AnnualByCategory?from=2026-01-01&to=2026-12-31
        // =====================================================
        [HttpGet]
        public JsonResult AnnualByCategory(string from, string to)
        {
            try
            {
                var range = ParseRange(from, to);

                var q = db.Alerts
                    .Include(a => a.AlertCategories)
                    .Where(a => a.IsDeleted == false
                        && (a.OccurredAt ?? a.CreatedAt) >= range.From
                        && (a.OccurredAt ?? a.CreatedAt) < range.ToExclusive
                        && a.AlertCategories != null);

                var rows = q
                    .Select(a => new
                    {
                        Year = SqlFunctions.DatePart("year", (a.OccurredAt ?? a.CreatedAt)),
                        Category = a.AlertCategories.CategoryName
                    })
                    .GroupBy(x => new { x.Year, x.Category })
                    .Select(g => new
                    {
                        Year = g.Key.Year.Value,
                        Category = g.Key.Category,
                        Total = g.Count()
                    })
                    .ToList();

                var years = rows.Select(r => r.Year).Distinct().OrderBy(y => y).ToList();
                var cats = rows.Select(r => r.Category).Distinct().OrderBy(c => c).ToList();

                var datasets = new List<object>();

                foreach (var cat in cats)
                {
                    var data = years
                        .Select(y => rows
                            .Where(r => r.Year == y && r.Category == cat)
                            .Select(r => r.Total)
                            .FirstOrDefault())
                        .ToList();

                    datasets.Add(new
                    {
                        label = cat,
                        data = data
                    });
                }

                return Json(new
                {
                    labels = years.Select(y => y.ToString()).ToArray(),
                    datasets = datasets
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // =====================================================
        // Helpers
        // =====================================================
        private (DateTime From, DateTime ToExclusive) ParseRange(string from, string to)
        {
            DateTime fromDt, toDt;

            if (!DateTime.TryParse(from, out fromDt))
                fromDt = DateTime.Today.AddDays(-30);

            if (!DateTime.TryParse(to, out toDt))
                toDt = DateTime.Today;

            fromDt = fromDt.Date;
            var toExclusive = toDt.Date.AddDays(1); // incluye todo el día "to"

            return (fromDt, toExclusive);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
