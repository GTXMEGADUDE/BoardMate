using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using BoardMate.Data;
using BoardMate.Models;
using BoardMate.ViewModels;

namespace BoardMate.Services
{
    public class RoomPlanService : IRoomPlanService
    {
        private readonly AppDbContext _context;

        private static readonly JsonSerializerOptions _jsonOptions =
            new JsonSerializerOptions(JsonSerializerDefaults.Web);

        public RoomPlanService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<RoomPlan>> GetPlansAsync()
        {
            return await _context.RoomPlans.AsNoTracking().ToListAsync();
        }

        public async Task<RoomPlan?> GetPlanByRoomIdAsync(int roomId)
        {
            return await _context.RoomPlans
                .FirstOrDefaultAsync(p => p.RoomId == roomId);
        }

        // CREATE or UPDATE
        public async Task SavePlanAsync(RoomPlan plan, int updatedByUserId)
        {
            var existing = await GetPlanByRoomIdAsync(plan.RoomId);

            if (existing == null)
            {
                plan.UpdatedByUserId = updatedByUserId;
                plan.CreatedAt = DateTime.UtcNow;
                _context.RoomPlans.Add(plan);
            }
            else
            {
                existing.WidthCm = plan.WidthCm;
                existing.LengthCm = plan.LengthCm;
                existing.ShapesJson = plan.ShapesJson;
                existing.UpdatedByUserId = updatedByUserId;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
        }

        public async Task<string?> CheckBedLinksAsync(int roomId, string shapesJson)
        {
            var roomBeds = await _context.Beds.AsNoTracking()
                .Where(b => b.RoomId == roomId)
                .ToDictionaryAsync(b => b.Id);

            var linked = new HashSet<int>();
            var shapes = JsonNode.Parse(shapesJson) as JsonArray ?? new JsonArray();

            foreach (var shape in shapes)
            {
                if (shape is not JsonObject obj)
                    return "Invalid shape in the drawing.";
                var type = obj["type"]?.ToString();
                foreach (var key in new[] { "bedId", "bedId2" })
                {
                    var value = obj[key];
                    if (value == null || value.GetValueKind() == JsonValueKind.Null)
                    {
                        continue;
                    }

                    if (!int.TryParse(value.ToString(), out int bedId) || !roomBeds.ContainsKey(bedId))
                    {
                        return "The drawing links a bed shape to a bed that is not in this room. Link it again or leave it unlinked.";
                    }

                    if (type != "bunk" && (type != "bed" || key == "bedId2"))
                        return "Link beds only to single beds or double-deck bunks.";

                    if (!linked.Add(bedId))
                    {
                        return $"{roomBeds[bedId].BedLabel} is linked to more than one bed shape. Link each bed only once.";
                    }

                }
            }

            var missing = roomBeds.Values
                .Where(b => b.Status != BedStatus.Available && !linked.Contains(b.Id))
                .Select(b => b.BedLabel).ToList();
            return missing.Count == 0 ? null :
                $"Occupied and reserved beds must remain on the plan. Place and link {string.Join(", ", missing)} before saving.";
        }

        public async Task UnlinkBedAsync(int bedId)
        {
            foreach (var plan in await _context.RoomPlans.ToListAsync())
            {
                var shapes = JsonNode.Parse(plan.ShapesJson) as JsonArray;
                if (shapes == null)
                {
                    continue;
                }

                bool changed = false;
                foreach (var shape in shapes.OfType<JsonObject>())
                {
                    foreach (var key in new[] { "bedId", "bedId2" })
                    {
                        if (shape[key] != null && shape[key]!.GetValueKind() == JsonValueKind.Number &&
                            shape[key]!.GetValue<int>() == bedId)
                        {
                            shape[key] = null;
                            changed = true;
                        }
                    }
                }

                if (changed)
                {
                    plan.ShapesJson = shapes.ToJsonString();
                    plan.UpdatedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();
        }

        // DELETE
        public async Task<bool> DeletePlanAsync(int roomId)
        {
            if (await _context.Beds.AnyAsync(b => b.RoomId == roomId && b.Status != BedStatus.Available))
                return false;

            var plan = await GetPlanByRoomIdAsync(roomId);
            if (plan != null)
            {
                _context.RoomPlans.Remove(plan);
                await _context.SaveChangesAsync();
            }
            return true;
        }

        public async Task<string> GetBedInfoJsonAsync(
            int roomId,
            bool showOccupants,
            List<int>? myBedIds = null)
        {
            var beds = await _context.Beds.AsNoTracking()
                .Where(b => b.RoomId == roomId)
                .ToListAsync();
            var bedIds = beds.Select(b => b.Id).ToList();

            var tenants = await _context.Tenants.AsNoTracking()
                .Where(t => t.BedId != null && bedIds.Contains(t.BedId.Value) &&
                    (t.Status == TenantStatus.Active || t.Status == TenantStatus.Reserved))
                .ToListAsync();

            var result = new Dictionary<int, PlanBedInfo>();

            foreach (var bed in beds)
            {
                var tenant = tenants.FirstOrDefault(t => t.BedId == bed.Id);
                result[bed.Id] = new PlanBedInfo
                {
                    Id = bed.Id,
                    Label = bed.BedLabel,
                    Status = bed.Status,
                    Occupant = showOccupants && tenant != null ? tenant.FullName : string.Empty,
                    IsMine = myBedIds != null && myBedIds.Contains(bed.Id)
                };
            }

            return JsonSerializer.Serialize(result, _jsonOptions);
        }

        public async Task<string> GetDesignerBedsJsonAsync(int roomId)
        {
            var beds = await _context.Beds.AsNoTracking()
                .Where(b => b.RoomId == roomId)
                .OrderBy(b => b.BedLabel)
                .Select(b => new
                {
                    id = b.Id,
                    label = b.BedLabel,
                    type = b.BedType,
                    status = b.Status
                })
                .ToListAsync();

            return JsonSerializer.Serialize(beds, _jsonOptions);
        }
    }
}
