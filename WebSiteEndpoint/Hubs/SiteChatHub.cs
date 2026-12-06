using Microsoft.AspNetCore.SignalR;

namespace WebSiteEndpoint.Hubs
{
    public class SiteChatHub:Hub
    {

        public override async Task OnConnectedAsync()
        {
             

           
        }
        public override Task OnDisconnectedAsync(Exception? exception)
        {
            return base.OnDisconnectedAsync(exception);
        }
    }
}
