using Microsoft.AspNet.SignalR;
using System.Threading.Tasks;

namespace RestaurantManagementSystem.Hubs
{
    public class RestaurantHub : Hub
    {
        public override Task OnConnected()
        {
            string userEmail = Context.User.Identity.IsAuthenticated ? Context.User.Identity.Name : "Khách chưa đăng nhập";
            System.Diagnostics.Debug.WriteLine($"[SIGNALR] Đã kết nối: ID {Context.ConnectionId} - User: {userEmail}");

            return base.OnConnected();
        }
        public override Task OnDisconnected(bool stopCalled)
        {
            System.Diagnostics.Debug.WriteLine($"[SIGNALR] Ngắt kết nối: ID {Context.ConnectionId}");

            return base.OnDisconnected(stopCalled);
        }
    }
}