using Microsoft.EntityFrameworkCore;
using BoardMate.Data;
using BoardMate.Models;
using BoardMate.ViewModels;

namespace BoardMate.Services
{
    public class TenantService : ITenantService
    {
        private readonly AppDbContext _context;
        private readonly IBillingService _billingService;
        private readonly IBedService _bedService;
        private readonly INotificationService _notificationService;

        public TenantService(
            AppDbContext context,
            IBillingService billingService,
            IBedService bedService,
            INotificationService notificationService)
        {
            _context = context;
            _billingService = billingService;
            _bedService = bedService;
            _notificationService = notificationService;
        }

        // Tenants matching the search (name, school, guardian or contact number)
        private IQueryable<Tenant> Filter(string searchTerm, string? status, bool archived)
        {
            var query = _context.Tenants.AsNoTracking()
                .Where(t => t.IsArchived == archived);

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(t =>
                    (t.FirstName + " " + t.LastName).Contains(searchTerm) ||
                    (t.School != null && t.School.Contains(searchTerm)) ||
                    (t.GuardianName != null && t.GuardianName.Contains(searchTerm)) ||
                    (t.ContactNumber != null && t.ContactNumber.Contains(searchTerm)));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(t => t.Status == status);
            }

            return query;
        }

        // READ: Tenants with search and pagination
        public async Task<List<Tenant>> GetTenantsAsync(
            string searchTerm,
            string? status,
            bool archived,
            int page,
            int pageSize)
        {
            return await Filter(searchTerm, status, archived)
                .OrderBy(t => t.LastName)
                .ThenBy(t => t.FirstName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
        }

        public async Task<int> GetTotalTenantsAsync(
            string searchTerm,
            string? status,
            bool archived)
        {
            return await Filter(searchTerm, status, archived).CountAsync();
        }

        public async Task<List<Tenant>> GetAllTenantsAsync()
        {
            return await _context.Tenants.AsNoTracking()
                .OrderBy(t => t.LastName)
                .ThenBy(t => t.FirstName)
                .ToListAsync();
        }

        public async Task<List<Tenant>> GetActiveTenantsAsync()
        {
            return await _context.Tenants.AsNoTracking()
                .Where(t => t.Status == TenantStatus.Active)
                .OrderBy(t => t.LastName)
                .ToListAsync();
        }

        public async Task<Tenant?> GetTenantByIdAsync(int id)
        {
            return await _context.Tenants
                .FirstOrDefaultAsync(t => t.Id == id);
        }

        public async Task<List<Tenant>> GetTenantsForUserAsync(int userId, bool isGuardian)
        {
            return await _context.Tenants.AsNoTracking()
                .Where(t => isGuardian ? t.GuardianUserId == userId : t.UserId == userId)
                .ToListAsync();
        }

        public async Task<List<BedAssignment>> GetStayHistoryAsync(int tenantId)
        {
            return await _context.BedAssignments.AsNoTracking()
                .Where(a => a.TenantId == tenantId)
                .OrderByDescending(a => a.StartDate)
                .ToListAsync();
        }

        public async Task<int?> GetLastBedIdAsync(int tenantId)
        {
            return await _context.BedAssignments
                .Where(a => a.TenantId == tenantId)
                .OrderByDescending(a => a.StartDate)
                .Select(a => (int?)a.BedId)
                .FirstOrDefaultAsync();
        }

        public async Task<string?> CheckRoomRuleAsync(string sex, int bedId)
        {
            var bed = await _context.Beds.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bedId);
            if (bed == null)
            {
                return "The selected bed does not exist.";
            }

            var room = await _context.Rooms.AsNoTracking().FirstAsync(r => r.Id == bed.RoomId);

            if (room.Gender != "Mixed" && room.Gender != sex)
            {
                return $"Room {room.RoomNumber} is for {room.Gender.ToLower()} tenants only.";
            }

            return null;
        }

        private async Task<BedAssignment?> GetCurrentStayAsync(int tenantId)
        {
            return await _context.BedAssignments
                .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.EndDate == null);
        }

        // CREATE: a tenant who moves in now (Active) or reserves a bed (Reserved)
        public async Task<string?> RegisterTenantAsync(Tenant tenant, bool isReservation)
        {
            if (tenant.BedId == null)
            {
                return "Please select a bed.";
            }

            var bed = await _context.Beds.FindAsync(tenant.BedId.Value);
            if (bed == null || bed.Status != BedStatus.Available)
            {
                return "The selected bed is no longer available. Please choose another bed.";
            }

            string? roomError = await CheckRoomRuleAsync(tenant.Sex, bed.Id);
            if (roomError != null)
            {
                return roomError;
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            tenant.Status = isReservation ? TenantStatus.Reserved : TenantStatus.Active;
            tenant.DepositPaid = 0;
            tenant.MoveInDate = tenant.MoveInDate.Date;
            tenant.CreatedAt = DateTime.UtcNow;
            _context.Tenants.Add(tenant);
            await _context.SaveChangesAsync();

            if (isReservation)
            {
                bed.Status = BedStatus.Reserved;
            }
            else
            {
                bed.Status = BedStatus.Occupied;
                _context.BedAssignments.Add(new BedAssignment
                {
                    TenantId = tenant.Id,
                    BedId = bed.Id,
                    StartDate = tenant.MoveInDate,
                    Remarks = "Move-in"
                });
            }

            bed.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return null;
        }

        // UPDATE: profile fields only
        public async Task UpdateTenantAsync(Tenant tenant)
        {
            tenant.UpdatedAt = DateTime.UtcNow;
            _context.Tenants.Update(tenant);
            await _context.SaveChangesAsync();
        }

        // A tenant with a reservation arrives and moves in
        public async Task<string?> CheckInAsync(int id, DateTime moveInDate)
        {
            var tenant = await GetTenantByIdAsync(id);
            if (tenant == null || tenant.Status != TenantStatus.Reserved || tenant.BedId == null)
            {
                return "Only tenants with a reservation can be checked in.";
            }

            var bed = await _context.Beds.FindAsync(tenant.BedId.Value);
            if (bed == null)
            {
                return "The reserved bed no longer exists.";
            }

            string? roomError = await CheckRoomRuleAsync(tenant.Sex, bed.Id);
            if (roomError != null)
            {
                return roomError;
            }

            tenant.Status = TenantStatus.Active;
            tenant.MoveInDate = moveInDate.Date;
            tenant.UpdatedAt = DateTime.UtcNow;
            bed.Status = BedStatus.Occupied;

            _context.BedAssignments.Add(new BedAssignment
            {
                TenantId = tenant.Id,
                BedId = bed.Id,
                StartDate = moveInDate.Date,
                Remarks = "Move-in (from reservation)"
            });

            await _context.SaveChangesAsync();
            return null;
        }

        public async Task<string?> CancelReservationAsync(int id)
        {
            var tenant = await GetTenantByIdAsync(id);
            if (tenant == null || tenant.Status != TenantStatus.Reserved)
            {
                return "Only reservations can be cancelled.";
            }

            if (tenant.BedId != null)
            {
                var bed = await _context.Beds.FindAsync(tenant.BedId.Value);
                if (bed != null)
                {
                    bed.Status = BedStatus.Available;
                }
            }

            tenant.Status = TenantStatus.Cancelled;
            tenant.BedId = null;
            tenant.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return null;
        }

        // Moves an active tenant to another bed
        public async Task<string?> TransferAsync(TransferViewModel model)
        {
            var tenant = await GetTenantByIdAsync(model.TenantId);
            if (tenant == null || tenant.Status != TenantStatus.Active)
            {
                return "Only active tenants can be transferred.";
            }

            var current = await GetCurrentStayAsync(tenant.Id);
            if (current == null)
            {
                return "This tenant has no current bed.";
            }

            if (model.TransferDate.Date <= current.StartDate)
            {
                return $"The transfer date must be after {current.StartDate:MMM d, yyyy}.";
            }

            var oldBed = await _context.Beds.FindAsync(current.BedId);
            var newBed = await _context.Beds.FindAsync(model.NewBedId);
            if (newBed == null || newBed.Status != BedStatus.Available)
            {
                return "The selected bed is not available.";
            }

            string? roomError = await CheckRoomRuleAsync(tenant.Sex, newBed.Id);
            if (roomError != null)
            {
                return roomError;
            }

            string oldBedName = await _bedService.GetBedNameAsync(current.BedId);
            string newBedName = await _bedService.GetBedNameAsync(newBed.Id);

            current.EndDate = model.TransferDate.Date;
            if (oldBed != null)
            {
                oldBed.Status = BedStatus.Available;
            }

            _context.BedAssignments.Add(new BedAssignment
            {
                TenantId = tenant.Id,
                BedId = newBed.Id,
                StartDate = model.TransferDate.Date,
                Remarks = $"Transferred from {oldBedName}. {model.Reason}".Trim()
            });

            newBed.Status = BedStatus.Occupied;
            tenant.BedId = newBed.Id;
            tenant.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            await _notificationService.SendToTenantAsync(tenant,
                "Room transfer",
                $"Your bed was changed from {oldBedName} to {newBedName} starting {model.TransferDate:MMMM d, yyyy}.",
                "/Portal");

            return null;
        }

        // Ends the stay, creates the final bill and settles the deposit
        public async Task<string?> MoveOutAsync(MoveOutViewModel model, int processedByUserId)
        {
            var tenant = await GetTenantByIdAsync(model.TenantId);
            if (tenant == null || tenant.Status != TenantStatus.Active)
            {
                return "Only active tenants can be moved out.";
            }

            var current = await GetCurrentStayAsync(tenant.Id);
            if (current == null)
            {
                return "This tenant has no current bed.";
            }

            if (model.MoveOutDate.Date <= current.StartDate)
            {
                return $"The move-out date must be after {current.StartDate:MMM d, yyyy}.";
            }

            // The tenant's share of the room's electricity and water until today
            var utilities = await _billingService.GetMoveOutUtilitiesAsync(model, true);
            if (utilities.Error != null)
            {
                return utilities.Error;
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            current.EndDate = model.MoveOutDate.Date;
            var bed = await _context.Beds.FindAsync(current.BedId);
            if (bed != null)
            {
                bed.Status = BedStatus.Available;
            }
            await _context.SaveChangesAsync();

            var finalBill = await _billingService.CreateFinalBillAsync(tenant, model, utilities, processedByUserId);

            tenant.Status = TenantStatus.MovedOut;
            tenant.MoveOutDate = model.MoveOutDate.Date;
            tenant.BedId = null;
            tenant.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            await _notificationService.SendToTenantAsync(tenant,
                "Final bill and deposit settlement",
                $"Final bill: ₱{finalBill.TotalAmount:N2}. Deposit applied: ₱{tenant.DepositApplied:N2}. Deposit refund: ₱{tenant.DepositRefund:N2}. Remaining balance: ₱{Math.Max(0, finalBill.Balance):N2}.",
                $"/Portal/Bill/{finalBill.Id}",
                model.MoveOutDate.Date == DateTime.Today ? DateTime.Now : model.MoveOutDate);

            return null;
        }

        // Archive hides a tenant who moved out or cancelled from the main list
        public async Task<string?> SetArchivedAsync(int id, bool archived)
        {
            var tenant = await GetTenantByIdAsync(id);
            if (tenant == null)
            {
                return "Tenant not found.";
            }

            if (archived && (tenant.Status == TenantStatus.Active || tenant.Status == TenantStatus.Reserved))
            {
                return "Only tenants who moved out or cancelled can be archived.";
            }

            tenant.IsArchived = archived;
            tenant.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return null;
        }

        // DELETE: the tenant and every bill, payment and stay of the tenant
        public async Task DeleteTenantAsync(int id)
        {
            var tenant = await GetTenantByIdAsync(id);
            if (tenant == null)
            {
                return;
            }

            if (tenant.BedId != null &&
                (tenant.Status == TenantStatus.Active || tenant.Status == TenantStatus.Reserved))
            {
                var bed = await _context.Beds.FindAsync(tenant.BedId.Value);
                if (bed != null)
                {
                    bed.Status = BedStatus.Available;
                }
            }

            var payments = await _context.Payments.Where(p => p.TenantId == id).ToListAsync();
            var bills = await _context.Bills.Where(b => b.TenantId == id).ToListAsync();

            _context.Payments.RemoveRange(payments);
            _context.Bills.RemoveRange(bills);
            _context.BedAssignments.RemoveRange(
                await _context.BedAssignments.Where(a => a.TenantId == id).ToListAsync());
            _context.Tenants.Remove(tenant);
            await _context.SaveChangesAsync();

            // Notifications about these bills and receipts no longer link to them
            foreach (var bill in bills)
            {
                await _notificationService.ClearLinkAsync($"/Portal/Bill/{bill.Id}");
            }
            foreach (var payment in payments)
            {
                await _notificationService.ClearLinkAsync($"/Portal/Receipt/{payment.Id}");
            }
        }
    }
}
