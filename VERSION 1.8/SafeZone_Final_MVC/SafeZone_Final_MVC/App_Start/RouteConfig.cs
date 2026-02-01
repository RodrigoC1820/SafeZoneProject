using System.Web.Mvc;
using System.Web.Routing;

namespace SafeZone_Final_MVC
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            routes.MapMvcAttributeRoutes(); // si usas atributos (no molesta si no)

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Landing", id = UrlParameter.Optional }
            );
        }
    }
}
