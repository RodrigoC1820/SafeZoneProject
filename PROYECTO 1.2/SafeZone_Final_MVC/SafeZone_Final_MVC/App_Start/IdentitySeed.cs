using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using SafeZone_Final_MVC.Models;
using System.Linq;

namespace SafeZone_Final_MVC.App_Start
{
    public static class IdentitySeed
    {
        public static void SeedRolesAndAdmin()
        {
            using (var context = new ApplicationDbContext())
            {
                var roleManager = new RoleManager<IdentityRole>(new RoleStore<IdentityRole>(context));
                var userManager = new UserManager<ApplicationUser>(new UserStore<ApplicationUser>(context));

                string[] roles = { "Admin", "Moderador", "Ciudadano" };

                foreach (var r in roles)
                {
                    if (!roleManager.RoleExists(r))
                        roleManager.Create(new IdentityRole(r));
                }

                // Admin por defecto
                var adminEmail = "admin@safezone.com";
                var adminPass = "Admin123*";

                var admin = userManager.FindByEmail(adminEmail);
                if (admin == null)
                {
                    admin = new ApplicationUser
                    {
                        UserName = adminEmail,
                        Email = adminEmail
                    };

                    var created = userManager.Create(admin, adminPass);
                    if (!created.Succeeded)
                        throw new System.Exception(string.Join(" | ", created.Errors));
                }

                if (!userManager.IsInRole(admin.Id, "Admin"))
                    userManager.AddToRole(admin.Id, "Admin");
            }
        }
    }
}
