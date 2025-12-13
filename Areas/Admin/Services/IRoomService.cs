using WebApplication4.ViewModels;
using WebApplication4.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace WebApplication4.Services
{
    public interface IRoomService
    {
        Task<bool> AddRoomWithEquipmentAsync(AddRoomWithEquipmentVM model);
        Task<bool> UpdateRoomWithEquipmentAsync(int roomId, AddRoomWithEquipmentVM model);
        Task<bool> DeleteRoomAsync(int roomId);
        Task<List<Room>> GetAllRoomsAsync();
        Task<Room?> GetRoomWithEquipmentAsync(int roomId);
        Task<List<RoomFeature>> GetAllFeaturesAsync();
    }
}
