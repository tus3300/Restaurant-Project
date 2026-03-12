using Microsoft.AspNet.SignalR;
using Microsoft.Owin;
using Owin;

[assembly: OwinStartup(typeof(RestaurantManagementSystem.Startup))]
namespace RestaurantManagementSystem
{
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        { 
            var idProvider = new SignalRUserIdProvider();
            GlobalHost.DependencyResolver.Register(typeof(IUserIdProvider), () => idProvider);

            app.MapSignalR();
        }
    }
}