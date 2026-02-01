using System;
using System.Linq;
using System.Web.Mvc;
using SafeZone_Final_MVC.Models;

namespace SafeZone_Final_MVC.Controllers
{
    public class StatsController : Controller
    {
        private readonly SafeZoneDB_Final_2026_LimpiaEntities db = new SafeZoneDB_Final_2026_LimpiaEntities();

        // GET: /Stats
        public ActionResult Index(DateTime? from, DateTime? to)
        {
            // Base: solo activas
            var q = db.Alerts.Where(a => a.IsDeleted == false);

            // Filtro por fechas (OccurredAt)
            if (from.HasValue)
            {
                var fromDate = from.Value.Date;
                q = q.Where(a => a.OccurredAt >= fromDate);
            }

            if (to.HasValue)
            {
                var toExclusive = to.Value.Date.AddDays(1);
                q = q.Where(a => a.OccurredAt < toExclusive);
            }

            var model = new StatsViewModel
            {
                From = from,
                To = to,
                Total = q.Count()
            };

            // =========================
            // 1) Alertas por MES (YYYY-MM)
            // =========================
            // Paso 1: Traer agrupado desde SQL (solo Year/Month y Count)
            var rawByMonth = q
                .GroupBy(a => new { a.OccurredAt.Year, a.OccurredAt.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Total = g.Count()
                })
                .OrderBy(x => x.Year)
                .ThenBy(x => x.Month)
                .ToList(); // aquí ya estamos en memoria

            // Paso 2: Formatear MonthLabel en memoria (aquí SÍ puedes usar ToString)
            model.ByMonth = rawByMonth
                .Select(x => new MonthCount
                {
                    MonthLabel = x.Year.ToString() + "-" + x.Month.ToString("D2"),
                    Total = x.Total
                })
                .ToList();

            // =========================
            // 2) Top 5 Ubicaciones (por Sector)
            // =========================
            model.TopLocations = q
                .Where(a => a.Locations != null)
                .GroupBy(a => a.Locations.Sector)
                .Select(g => new LocationCount
                {
                    Sector = g.Key,
                    Total = g.Count()
                })
                .OrderByDescending(x => x.Total)
                .Take(5)
                .ToList();

            return View(model);
        }
    }
}
