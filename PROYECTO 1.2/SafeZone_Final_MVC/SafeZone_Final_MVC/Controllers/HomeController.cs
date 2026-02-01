using System.Web.Mvc;

namespace SafeZone_Final_MVC.Controllers
{
    public class HomeController : Controller
    {
        [AllowAnonymous]
        public ActionResult Landing()
        {
            return View();
        }

        [AllowAnonymous]
        public ActionResult Index()
        {
            // Si quieres que /Home/Index también muestre la landing:
            return RedirectToAction("Landing");
        }
    }
}
