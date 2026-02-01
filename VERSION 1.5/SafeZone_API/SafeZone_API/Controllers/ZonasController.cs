using System;
using System.Web.Http;

namespace SafeZone_API.Controllers
{
    [RoutePrefix("api/zonas")]
    public class ZonasController : ApiController
    {
        // GET: api/zonas/{sector}
        [HttpGet]
        [Route("{sector}")]
        public IHttpActionResult Get(string sector)
        {
            if (string.IsNullOrWhiteSpace(sector))
                return BadRequest("El sector es requerido.");

            var s = sector.Trim();

            // Simulación simple (puedes mejorar luego con BD o reglas)
            var lower = s.ToLowerInvariant();

            bool esRiesgosa;
            string nivel;
            string recomendacion;

            if (lower.Contains("parque"))
            {
                esRiesgosa = true;
                nivel = "Alto";
                recomendacion = "Evitar transitar solo de noche. Reportar movimientos sospechosos.";
            }
            else if (lower.Contains("terminal"))
            {
                esRiesgosa = true;
                nivel = "Medio";
                recomendacion = "Mantener pertenencias seguras y preferir zonas iluminadas.";
            }
            else if (lower.Contains("barrio"))
            {
                esRiesgosa = false;
                nivel = "Bajo";
                recomendacion = "Zona generalmente segura. Mantener precaución estándar.";
            }
            else
            {
                esRiesgosa = false;
                nivel = "Sin datos";
                recomendacion = "No existe información suficiente. Mantener precaución.";
            }

            var result = new
            {
                sector = s,
                esRiesgosa = esRiesgosa,
                nivelRiesgo = nivel,
                recomendacion = recomendacion
            };

            return Ok(result);
        }
    }
}
