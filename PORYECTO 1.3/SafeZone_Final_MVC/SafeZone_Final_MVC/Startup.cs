using Microsoft.Owin;
using Owin;

[assembly: OwinStartup(typeof(SafeZone_Final_MVC.Startup))]
namespace SafeZone_Final_MVC
{
    public partial class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            ConfigureAuth(app);
        }
    }
}
