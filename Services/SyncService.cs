using Microsoft.EntityFrameworkCore.Infrastructure;
using Weckest.Game;

namespace GameEngine.Services
{
    public class SyncService(RoomEngineService.RoomEngineServiceClient roomEngineClient, GameDbContext context_)
    {
        public async void Sync<T>() where T : class
        {
            
        }
    }
}