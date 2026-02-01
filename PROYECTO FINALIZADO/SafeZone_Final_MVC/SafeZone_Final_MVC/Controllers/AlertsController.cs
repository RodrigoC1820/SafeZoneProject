using Newtonsoft.Json;
using Rotativa;
using Rotativa.Options; // ✅ NECESARIO para Orientation, Size, Margins
using SafeZone_Final_MVC.Models;
using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace SafeZone_Final_MVC.Controllers
{
    public class AlertsController : Controller
    {
        private SafeZoneDB_Quito_2026Entities db = new SafeZoneDB_Quito_2026Entities();

        // ✅ Tu API real
        private const string ApiBase = "https://localhost:44329";

        // =====================================================
        // INDEX (público)
        // =====================================================
        public ActionResult Index(string q, int? categoryId, int? statusId, int? locationId)
        {
            LoadIndexFilters(categoryId, statusId, locationId);

            var query = db.Alerts
                .Include(a => a.AlertCategories)
                .Include(a => a.AlertStatuses)
                .Include(a => a.Locations)
                .Include(a => a.Users)
                .Where(a => a.IsDeleted == false)
                .AsQueryable();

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

            if (categoryId.HasValue) query = query.Where(a => a.CategoryId == categoryId.Value);
            if (statusId.HasValue) query = query.Where(a => a.StatusId == statusId.Value);
            if (locationId.HasValue) query = query.Where(a => a.LocationId == locationId.Value);

            var alerts = query.OrderByDescending(a => a.CreatedAt).ToList();
            return View(alerts);
        }

        // =====================================================
        // ✅ JSON para botón "Consultar Riesgo (API)"
        // GET: /Alerts/ConsultarRiesgo?id=324
        // =====================================================
        [HttpGet]
        public async Task<ActionResult> ConsultarRiesgo(int id)
        {
            try
            {
                var alert = db.Alerts
                    .Include(a => a.Locations)
                    .FirstOrDefault(a => a.AlertId == id && a.IsDeleted == false);

                if (alert == null)
                    return Json(new { ok = false, error = "No existe la alerta." }, JsonRequestBehavior.AllowGet);

                var sector = alert.Locations != null ? alert.Locations.Sector : null;

                if (string.IsNullOrWhiteSpace(sector))
                    return Json(new { ok = false, error = "La alerta no tiene sector asociado." }, JsonRequestBehavior.AllowGet);

                var risk = await GetRiesgoZonaFromApi(sector);

                return Json(new { ok = true, sector, risk }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // =====================================================
        // DETAILS (público)
        // =====================================================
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

            // opcional: precargar riesgo
            try
            {
                var sector = alert.Locations != null ? alert.Locations.Sector : null;
                if (!string.IsNullOrWhiteSpace(sector))
                    ViewBag.RiesgoZona = await GetRiesgoZonaFromApi(sector);
            }
            catch { ViewBag.RiesgoZona = null; }

            return View(alert);
        }

        // =====================================================
        // ✅ VISTA LIMPIA PARA PDF (HTML)
        // GET: /Alerts/DetailsPdf/5
        // =====================================================
        [HttpGet]
        public async Task<ActionResult> DetailsPdf(int id)
        {
            var alert = db.Alerts
                .Include(a => a.AlertCategories)
                .Include(a => a.AlertStatuses)
                .Include(a => a.Locations)
                .Include(a => a.Users)
                .FirstOrDefault(a => a.AlertId == id && a.IsDeleted == false);

            if (alert == null) return HttpNotFound();

            // opcional: incluir riesgo en el PDF
            try
            {
                var sector = alert.Locations != null ? alert.Locations.Sector : null;
                if (!string.IsNullOrWhiteSpace(sector))
                    ViewBag.RiesgoZona = await GetRiesgoZonaFromApi(sector);
            }
            catch { ViewBag.RiesgoZona = null; }

            // la vista DetailsPdf debe tener Layout = null
            return View("DetailsPdf", alert);
        }

        // =====================================================
        // ✅ DESCARGA PDF (archivo)
        // GET: /Alerts/DownloadPdf/5
        // =====================================================
        [HttpGet]
        public async Task<ActionResult> DownloadPdf(int id)
        {
            var alert = db.Alerts
                .Include(a => a.AlertCategories)
                .Include(a => a.AlertStatuses)
                .Include(a => a.Locations)
                .Include(a => a.Users)
                .FirstOrDefault(a => a.AlertId == id && a.IsDeleted == false);

            if (alert == null) return HttpNotFound();

            // (Opcional) riesgo dentro del pdf
            try
            {
                var sector = alert.Locations != null ? alert.Locations.Sector : null;
                if (!string.IsNullOrWhiteSpace(sector))
                    ViewBag.RiesgoZona = await GetRiesgoZonaFromApi(sector);
            }
            catch { ViewBag.RiesgoZona = null; }

            var fileName = $"Alerta_{alert.AlertId}_{DateTime.Now:yyyyMMdd_HHmm}.pdf";

            return new ViewAsPdf("DetailsPdf", alert)
            {
                FileName = fileName,
                PageOrientation = Orientation.Portrait,
                PageSize = Size.A4,
                PageMargins = new Margins(12, 12, 12, 12),
                CustomSwitches = "--disable-smart-shrinking"
            };
        }

        // =====================================================
        // ConsultarRiesgoZona (Redirect) - se deja igual
        // =====================================================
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
                TempData["RiesgoZona"] = risk;
                TempData["Ok"] = "Consulta de Riesgo realizada correctamente.";
            }
            catch (Exception ex)
            {
                TempData["Err"] = "Error consultando microservicio: " + ex.Message;
            }

            return RedirectToAction("Details", new { id = id.Value });
        }

        // =====================================================
        // CREATE (solo logueados)
        // =====================================================
        [Authorize(Roles = "Admin,Moderador")]
        public ActionResult Create()
        {
            LoadDropdowns();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderador,Ciudadano")]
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

        // =====================================================
        // EDIT/DELETE (solo Admin y Moderador)
        // =====================================================
        [Authorize(Roles = "Admin,Moderador")]
        public ActionResult Edit(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var alert = db.Alerts.Find(id);
            if (alert == null) return HttpNotFound();

            LoadDropdowns(alert);
            return View(alert);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderador")]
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

        [Authorize(Roles = "Admin,Moderador")]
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

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Moderador")]
        public ActionResult DeleteConfirmed(int id)
        {
            var alert = db.Alerts.Find(id);
            if (alert == null) return HttpNotFound();

            alert.IsDeleted = true;
            alert.DeletedAt = DateTime.Now;
            alert.UpdatedAt = DateTime.Now;

            db.Entry(alert).State = EntityState.Modified;
            db.SaveChanges();

            TempData["Ok"] = "🗑️ Alerta eliminada (soft delete).";
            return RedirectToAction("Index");
        }

        // =====================================================
        // Helpers
        // =====================================================
        private void LoadDropdowns(Alerts alert = null)
        {
            ViewBag.CategoryId = new SelectList(db.AlertCategories, "CategoryId", "CategoryName", alert?.CategoryId);
            ViewBag.StatusId = new SelectList(db.AlertStatuses, "StatusId", "StatusName", alert?.StatusId);
            ViewBag.LocationId = new SelectList(db.Locations, "LocationId", "Sector", alert?.LocationId);

            ViewBag.ReportedById = new SelectList(
                db.Users.Where(u => u.IsActive == true),
                "UserId",
                "FullName",
                alert?.ReportedById
            );
        }

        private void LoadIndexFilters(int? categoryId, int? statusId, int? locationId)
        {
            ViewBag.CategoryId = new SelectList(db.AlertCategories.OrderBy(x => x.CategoryName), "CategoryId", "CategoryName", categoryId);
            ViewBag.StatusId = new SelectList(db.AlertStatuses.OrderBy(x => x.StatusName), "StatusId", "StatusName", statusId);
            ViewBag.LocationId = new SelectList(db.Locations.OrderBy(x => x.Sector), "LocationId", "Sector", locationId);
        }

        // ✅ Helper API /api/zonas/{sector}
        private async Task<ZonaRiesgoResult> GetRiesgoZonaFromApi(string sector)
        {
            var url = $"{ApiBase}/api/zonas/{Uri.EscapeDataString(sector)}";

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

            using (var handler = new HttpClientHandler())
            {
                handler.ServerCertificateCustomValidationCallback = (msg, cert, chain, errors) => true;

                using (var client = new HttpClient(handler))
                {
                    client.Timeout = TimeSpan.FromSeconds(8);
                    client.DefaultRequestHeaders.Accept.Clear();
                    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");

                    var response = await client.GetAsync(url);

                    if (!response.IsSuccessStatusCode)
                        throw new Exception($"API respondió {(int)response.StatusCode} {response.ReasonPhrase}");

                    var body = await response.Content.ReadAsStringAsync();

                    if (!string.IsNullOrWhiteSpace(body) && body.TrimStart().StartsWith("<"))
                        throw new Exception("La API devolvió HTML (no JSON). Revisa endpoint y que la API esté corriendo.");

                    return JsonConvert.DeserializeObject<ZonaRiesgoResult>(body);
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
