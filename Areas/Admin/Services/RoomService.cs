using Microsoft.EntityFrameworkCore;
using WebApplication4.ViewModels;
using WebApplication4.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace WebApplication4.Services
{
    public class RoomService : IRoomService
    {
        private readonly AppDbContext _context;

        public RoomService(AppDbContext context)
        {
            _context = context;
        }

        // =================== CREATE ===================
        public async Task<bool> AddRoomWithEquipmentAsync(AddRoomWithEquipmentVM model)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var room = new Room
                    {
                        Name = model.Name,
                        Description = model.Description,
                        Capacity = model.Capacity,
                        PricePerHour = model.PricePerHour,
                        Location = model.Location,
                        ImageUrl = model.ImageUrl,
                        IsAvailable = model.IsAvailable,
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now
                    };

                    _context.Rooms.Add(room);
                    await _context.SaveChangesAsync();

                    // Thêm thiết bị
                    if (model.EquipmentList != null && model.EquipmentList.Any())
                    {
                        var equipments = model.EquipmentList
                            .Where(e => !string.IsNullOrEmpty(e.Name))
                            .Select(e => new Equipment
                            {
                                Name = e.Name,
                                Description = e.Description,
                                SerialNumber = e.SerialNumber,
                                PurchaseDate = e.PurchaseDate,
                                IsOperational = e.IsOperational,
                                Status = e.Status,
                                RoomId = room.Id
                            }).ToList();

                        _context.Equipment.AddRange(equipments);
                    }

                    // Thêm feature map
                    if (model.SelectedFeatureIds != null && model.SelectedFeatureIds.Any())
                    {
                        var maps = model.SelectedFeatureIds.Select(fid => new RoomFeatureMap
                        {
                            RoomId = room.Id,
                            FeatureId = fid
                        }).ToList();
                        _context.RoomFeatureMaps.AddRange(maps);
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return true;
                }
                catch
                {
                    await transaction.RollbackAsync();
                    return false;
                }
            });
        }

        // =================== UPDATE ===================
        public async Task<bool> UpdateRoomWithEquipmentAsync(int roomId, AddRoomWithEquipmentVM model)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var room = await _context.Rooms
                        .Include(r => r.Equipment)
                        .Include(r => r.RoomFeatures)
                        .FirstOrDefaultAsync(r => r.Id == roomId);

                    if (room == null) return false;

                    room.Name = model.Name;
                    room.Description = model.Description;
                    room.Capacity = model.Capacity;
                    room.PricePerHour = model.PricePerHour;
                    room.Location = model.Location;
                    room.ImageUrl = model.ImageUrl;
                    room.IsAvailable = model.IsAvailable;
                    room.UpdatedAt = DateTime.Now;

                    // Cập nhật thiết bị: Xóa cũ + Thêm mới
                    if (room.Equipment.Any())
                        _context.Equipment.RemoveRange(room.Equipment);

                    if (model.EquipmentList != null && model.EquipmentList.Any())
                    {
                        var equipments = model.EquipmentList
                            .Where(e => !string.IsNullOrEmpty(e.Name))
                            .Select(e => new Equipment
                            {
                                Name = e.Name,
                                Description = e.Description,
                                SerialNumber = e.SerialNumber,
                                PurchaseDate = e.PurchaseDate,
                                IsOperational = e.IsOperational,
                                Status = e.Status,
                                RoomId = room.Id
                            }).ToList();
                        _context.Equipment.AddRange(equipments);
                    }

                    // Cập nhật feature: Xóa cũ + Thêm mới
                    if (room.RoomFeatures.Any())
                        _context.RoomFeatureMaps.RemoveRange(room.RoomFeatures);

                    if (model.SelectedFeatureIds != null && model.SelectedFeatureIds.Any())
                    {
                        var maps = model.SelectedFeatureIds.Select(fid => new RoomFeatureMap
                        {
                            RoomId = room.Id,
                            FeatureId = fid
                        }).ToList();
                        _context.RoomFeatureMaps.AddRange(maps);
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return true;
                }
                catch
                {
                    await transaction.RollbackAsync();
                    return false;
                }
            });
        }

        // =================== DELETE ===================
        public async Task<bool> DeleteRoomAsync(int roomId)
        {
            var room = await _context.Rooms
                .Include(r => r.Equipment)
                .Include(r => r.RoomFeatures)
                .FirstOrDefaultAsync(r => r.Id == roomId);

            if (room == null) return false;

            if (room.Equipment.Any())
                _context.Equipment.RemoveRange(room.Equipment);

            if (room.RoomFeatures.Any())
                _context.RoomFeatureMaps.RemoveRange(room.RoomFeatures);

            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();
            return true;
        }

        // =================== READ ===================
        public async Task<List<Room>> GetAllRoomsAsync()
        {
            return await _context.Rooms
                .Include(r => r.Equipment)
                .Include(r => r.RoomFeatures)
                .ThenInclude(rf => rf.Feature)
                .OrderBy(r => r.Name)
                .ToListAsync();
        }

        public async Task<Room?> GetRoomWithEquipmentAsync(int roomId)
        {
            return await _context.Rooms
                .Include(r => r.Equipment)
                .Include(r => r.RoomFeatures)
                .ThenInclude(rf => rf.Feature)
                .FirstOrDefaultAsync(r => r.Id == roomId);
        }

        public async Task<List<RoomFeature>> GetAllFeaturesAsync()
        {
            return await _context.RoomFeatures
                .OrderBy(f => f.Name)
                .ToListAsync();
        }
    }
}
