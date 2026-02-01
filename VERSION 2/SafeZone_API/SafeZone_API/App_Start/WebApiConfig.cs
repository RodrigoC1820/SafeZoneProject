using System.Web.Http;
using System.Web.Http.Cors;

namespace SafeZone_API
{
    public static class WebApiConfig
    {
        public static void Register(HttpConfiguration config)
        {
            // CORS (para que tu MVC pueda consumir la API)
            var cors = new EnableCorsAttribute(origins: "*", headers: "*", methods: "*");
            config.EnableCors(cors);

            // Rutas por atributos (porque tu controller usa [RoutePrefix] y [Route])
            config.MapHttpAttributeRoutes();

            // Ruta convencional (por si tienes controllers sin atributos)
            config.Routes.MapHttpRoute(
                name: "DefaultApi",
                routeTemplate: "api/{controller}/{id}",
                defaults: new { id = RouteParameter.Optional }
            );

            // (Opcional) Para que siempre responda JSON
            config.Formatters.XmlFormatter.SupportedMediaTypes.Clear();
        }
    }
}
