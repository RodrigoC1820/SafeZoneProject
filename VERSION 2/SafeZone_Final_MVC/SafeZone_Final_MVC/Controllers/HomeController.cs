using System.Web.Mvc;

namespace SafeZone_Final_MVC.Controllers
{
    public class HomeController : Controller
    {
        // GET: /Home/Landing
        [AllowAnonymous]
        public ActionResult Landing()
        {
            return View();
        }

        // (Opcional) si quieres que /Home/Index no se use
        [AllowAnonymous]
        public ActionResult Index()
        {
            return RedirectToAction("Landing");
        }
    }
}
