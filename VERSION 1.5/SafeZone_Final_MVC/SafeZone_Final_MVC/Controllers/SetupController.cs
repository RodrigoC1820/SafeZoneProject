using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using SafeZone_Final_MVC.Models;
using System.Linq;
using System.Web.Mvc;

namespace SafeZone_Final_MVC.Controllers
{
    public class SetupController : Controller
    {
        // /Setup/Seed
        public ActionResult Seed()
        {
            using (var context = new ApplicationDbContext())
            {
                var roleManager = new RoleManager<IdentityRole>(new RoleStore<IdentityRole>(context));
                var userManager = new UserManager<ApplicationUser>(new UserStore<ApplicationUser>(context));

                string[] roles = { "Admin", "Moderador", "Ciudadano" };

                foreach (var r in roles)
                    if (!roleManager.RoleExists(r))
                        roleManager.Create(new IdentityRole(r));

                // crear admin por defecto
                var adminEmail = "admin@safezone.com";
                var adminPass = "Admin123*";

                var admin = userManager.FindByEmail(adminEmail);
                if (admin == null)
                {
                    admin = new ApplicationUser { UserName = adminEmail, Email = adminEmail };
                    var created = userManager.Create(admin, adminPass);
                    if (!created.Succeeded)
                        return Content("Error creando admin: " + string.Join(" | ", created.Errors));
                }

                if (!userManager.IsInRole(admin.Id, "Admin"))
                    userManager.AddToRole(admin.Id, "Admin");

                return Content("OK ✅ Roles creados y admin listo. Email: admin@safezone.com Pass: Admin123*");
            }
        }
    }
}
