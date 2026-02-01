using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Mvc;
using Newtonsoft.Json;
using SafeZone_Final_MVC.Models;

namespace SafeZone_Final_MVC.Controllers
{
    public class AlertsController : Controller
    {
        // ✅ AJUSTA si tu contexto tiene otro nombre
        private SafeZoneDB_Final_2026_LimpiaEntities db = new SafeZoneDB_Final_2026_LimpiaEntities();

        // ✅ URL base de tu API (según lo que dijiste: 44329)
        private const string ApiBase = "https://localhost:44329";

        // GET: Alerts
        // Filtros: q, categoryId, statusId, locationId
        public ActionResult Index(string q, int? categoryId, int? statusId, int? locationId)
        {
            // 1) Cargar combos SIEMPRE (para que no reviente ViewBag)
            LoadIndexFilters(categoryId, statusId, locationId);

            // 2) Query base
            var query = db.Alerts
                .Include(a => a.AlertCategories)
                .Include(a => a.AlertStatuses)
                .Include(a => a.Locations)
                .Include(a => a.Users)
                .AsQueryable();

            // 3) No mostrar eliminadas (si tu campo IsDeleted es bool NO nullable)
            //    ✅ Si es bool: solo "== false"
            //    ✅ Si fuera bool?: usa "== false || == null"
            query = query.Where(a => a.IsDeleted == false);

            // 4) Filtro texto
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(a =>
                    a.Title.Contains(q) ||
                    a.Description.Contains(q) ||
                    (a.Locations != null && a.Locations.Sector.Contains(q)) ||
                    (a.Users != null && a.Users.FullName.Contains(q))
                );
            }

            // 5) Filtros combos
            if (categoryId.HasValue) query = query.Where(a => a.CategoryId == categoryId.Value);
            if (statusId.HasValue) query = query.Where(a => a.StatusId == statusId.Value);
            if (locationId.HasValue) query = query.Where(a => a.LocationId == locationId.Value);

            var alerts = query
                .OrderByDescending(a => a.CreatedAt)
                .ToList();

            return View(alerts);
        }

        // GET: Alerts/Details/5
        public async Task<ActionResult> Details(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var alert = db.Alerts
                .Include(a => a.AlertCategories)
                .Include(a => a.AlertStatuses)
                .Include(a => a.Locations)
                .Include(a => a.Users)
                .FirstOrDefault(a => a.AlertId == id.Value);

            if (alert == null) return HttpNotFound();

            // (Opcional) Intentar precargar el riesgo para mostrarlo directo
            // Si prefieres solo cuando den clic al botón, comenta esto.
            try
            {
                var sector = alert.Locations != null ? alert.Locations.Sector : null;
                if (!string.IsNullOrWhiteSpace(sector))
                {
                    var risk = await GetRiesgoZonaFromApi(sector);
                    ViewBag.RiesgoZona = risk;
                }
            }
            catch
            {
                // No romper Details si la API falla
                ViewBag.RiesgoZona = null;
            }

            return View(alert);
        }

        // ✅ ESTE ES EL BOTÓN QUE TE DABA 404 (ya existe)
        // GET: Alerts/ConsultarRiesgoZona/5
        public async Task<ActionResult> ConsultarRiesgoZona(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var alert = db.Alerts
                .Include(a => a.Locations)
                .FirstOrDefault(a => a.AlertId == id.Value);

            if (alert == null) return HttpNotFound();

            var sector = alert.Locations != null ? alert.Locations.Sector : null;
            if (string.IsNullOrWhiteSpace(sector))
            {
                TempData["Err"] = "Esta alerta no tiene ubicación (Sector).";
                return RedirectToAction("Details", new { id = id.Value });
            }

            try
            {
                var risk = await GetRiesgoZonaFromApi(sector);
                TempData["RiesgoZona"] = risk; // lo mostramos en Details
                TempData["Ok"] = "Consulta de Riesgo realizada correctamente.";
            }
            catch (Exception ex)
            {
                TempData["Err"] = "Error consultando microservicio: " + ex.Message;
            }

            return RedirectToAction("Details", new { id = id.Value });
        }

        // GET: Alerts/Create
        public ActionResult Create()
        {
            LoadDropdowns();
            return View();
        }

        // POST: Alerts/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Title,Description,Severity,OccurredAt,CategoryId,StatusId,LocationId,ReportedById")] Alerts alert)
        {
            if (ModelState.IsValid)
            {
                alert.CreatedAt = DateTime.Now;
                alert.UpdatedAt = DateTime.Now;
                alert.IsDeleted = false;

                db.Alerts.Add(alert);
                db.SaveChanges();

                TempData["Ok"] = "✅ Alerta creada correctamente.";
                return RedirectToAction("Index");
            }

            LoadDropdowns(alert);
            return View(alert);
        }

        // GET: Alerts/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var alert = db.Alerts.Find(id);
            if (alert == null) return HttpNotFound();

            LoadDropdowns(alert);
            return View(alert);
        }

        // POST: Alerts/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "AlertId,Title,Description,Severity,OccurredAt,CategoryId,StatusId,LocationId,ReportedById,CreatedAt,IsDeleted")] Alerts alert)
        {
            if (ModelState.IsValid)
            {
                alert.UpdatedAt = DateTime.Now;

                db.Entry(alert).State = EntityState.Modified;
                db.SaveChanges();

                TempData["Ok"] = "✅ Alerta actualizada.";
                return RedirectToAction("Details", new { id = alert.AlertId });
            }

            LoadDropdowns(alert);
            return View(alert);
        }

        // GET: Alerts/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var alert = db.Alerts
                .Include(a => a.AlertCategories)
                .Include(a => a.AlertStatuses)
                .Include(a => a.Locations)
                .Include(a => a.Users)
                .FirstOrDefault(a => a.AlertId == id.Value);

            if (alert == null) return HttpNotFound();

            return View(alert);
        }

        // POST: Alerts/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var alert = db.Alerts.Find(id);
            if (alert == null) return HttpNotFound();

            // Soft delete
            alert.IsDeleted = true;
            alert.DeletedAt = DateTime.Now;
            alert.UpdatedAt = DateTime.Now;

            db.Entry(alert).State = EntityState.Modified;
            db.SaveChanges();

            TempData["Ok"] = "🗑️ Alerta eliminada (soft delete).";
            return RedirectToAction("Index");
        }

        // =========================
        // Helpers
        // =========================

        private void LoadDropdowns(Alerts alert = null)
        {
            ViewBag.CategoryId = new SelectList(db.AlertCategories, "CategoryId", "CategoryName", alert?.CategoryId);
            ViewBag.StatusId = new SelectList(db.AlertStatuses, "StatusId", "StatusName", alert?.StatusId);
            ViewBag.LocationId = new SelectList(db.Locations, "LocationId", "Sector", alert?.LocationId);

            // Si IsActive es bool (no nullable): u.IsActive == true
            // Si IsActive fuera bool?: (u.IsActive ?? false) == true
            ViewBag.ReportedById = new SelectList(
                db.Users.Where(u => u.IsActive == true),
                "UserId",
                "FullName",
                alert?.ReportedById
            );
        }

        private void LoadIndexFilters(int? categoryId, int? statusId, int? locationId)
        {
            var cat = db.AlertCategories.OrderBy(x => x.CategoryName).ToList();
            var st = db.AlertStatuses.OrderBy(x => x.StatusName).ToList();
            var loc = db.Locations.OrderBy(x => x.Sector).ToList();

            ViewBag.CategoryId = new SelectList(cat, "CategoryId", "CategoryName", categoryId);
            ViewBag.StatusId = new SelectList(st, "StatusId", "StatusName", statusId);
            ViewBag.LocationId = new SelectList(loc, "LocationId", "Sector", locationId);
        }

        private async Task<ZonaRiesgoResult> GetRiesgoZonaFromApi(string sector)
        {
            // endpoint: /api/zonas/{sector}
            var url = $"{ApiBase}/api/zonas/{Uri.EscapeDataString(sector)}";

            // Importante: evitar problemas SSL local
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            using (var handler = new HttpClientHandler())
            {
                // ⚠️ Solo para desarrollo local: ignora certificado
                handler.ServerCertificateCustomValidationCallback = (msg, cert, chain, errors) => true;

                using (var client = new HttpClient(handler))
                {
                    client.Timeout = TimeSpan.FromSeconds(8);
                    var response = await client.GetAsync(url);
                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception($"API respondió {(int)response.StatusCode} {response.ReasonPhrase}");
                    }

                    var json = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<ZonaRiesgoResult>(json);
                    return result;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
