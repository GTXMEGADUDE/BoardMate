using Microsoft.EntityFrameworkCore;
using BoardMate.Data;
using BoardMate.Models;
using BoardMate.ViewModels;

namespace BoardMate.Services
{
    // Computes monthly bills, shares the room's utilities among its occupants,
    // carries unpaid balances over and builds the tenant ledger.
    public class BillingService : IBillingService
    {
        private readonly AppDbContext _context;
        private readonly ISettingService _settingService;
        private readonly INotificationService _notificationService;

        public BillingService(
            AppDbContext context,
            ISettingService settingService,
            INotificationService notificationService)
        {
            _context = context;
            _settingService = settingService;
            _notificationService = notificationService;
        }

        // Number of days of a stay between "from" and "to".
        // The start date is counted, the end date (day the tenant left) is not.
        public static int OverlapDays(DateTime start, DateTime? end, DateTime from, DateTime to)
        {
            var first = start > from ? start : from;
            var last = end != null && end.Value < to ? end.Value : to;

            int days = (last - first).Days;
            return days > 0 ? days : 0;
        }

        // Number of days of a stay that fall inside the month
        public static int DaysInMonth(DateTime start, DateTime? end, int year, int month)
        {
            var monthStart = new DateTime(year, month, 1);
            return OverlapDays(start, end, monthStart, monthStart.AddMonths(1));
        }

        // Bills are due on the due day of the following month
        private static DateTime GetDueDate(int year, int month, int dueDay)
        {
            var nextMonth = new DateTime(year, month, 1).AddMonths(1);
            int day = Math.Min(dueDay, DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month));
            return new DateTime(nextMonth.Year, nextMonth.Month, day);
        }

        // READ: Bills with filters
        public async Task<List<Bill>> GetBillsAsync(
            int? year,
            int? month,
            string? status,
            string searchTerm)
        {
            var query = _context.Bills.AsNoTracking();

            if (year.HasValue)
            {
                query = query.Where(b => b.Year == year.Value);
            }

            if (month.HasValue)
            {
                query = query.Where(b => b.Month == month.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var tenantIds = await _context.Tenants
                    .Where(t => (t.FirstName + " " + t.LastName).Contains(searchTerm))
                    .Select(t => t.Id)
                    .ToListAsync();

                query = query.Where(b => tenantIds.Contains(b.TenantId));
            }

            var bills = await query
                .OrderByDescending(b => b.Year)
                .ThenByDescending(b => b.Month)
                .ThenBy(b => b.Id)
                .ToListAsync();

            // The status is computed from the amounts and today's date, so it is filtered here
            if (!string.IsNullOrWhiteSpace(status))
            {
                bills = bills.Where(b => b.Status == status).ToList();
            }

            return bills;
        }

        public async Task<Bill?> GetBillByIdAsync(int id)
        {
            return await _context.Bills
                .FirstOrDefaultAsync(b => b.Id == id);
        }

        public async Task<List<Bill>> GetBillsByTenantAsync(int tenantId)
        {
            return await _context.Bills.AsNoTracking()
                .Where(b => b.TenantId == tenantId)
                .OrderByDescending(b => b.Year)
                .ThenByDescending(b => b.Month)
                .ThenByDescending(b => b.Id)
                .ToListAsync();
        }

        public async Task<Bill?> GetLatestOpenBillAsync(int tenantId)
        {
            return await _context.Bills
                .Where(b => b.TenantId == tenantId && !b.IsCarriedOver)
                .OrderByDescending(b => b.Year)
                .ThenByDescending(b => b.Month)
                .ThenByDescending(b => b.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<decimal> GetOutstandingBalanceAsync(int tenantId)
        {
            var bill = await GetLatestOpenBillAsync(tenantId);
            return bill == null || bill.Balance < 0 ? 0 : bill.Balance;
        }

        public async Task<Dictionary<int, decimal>> GetOutstandingBalancesAsync()
        {
            var bills = await _context.Bills.AsNoTracking()
                .Where(b => !b.IsCarriedOver)
                .ToListAsync();

            return bills
                .GroupBy(b => b.TenantId)
                .ToDictionary(
                    g => g.Key,
                    g => Math.Max(0, g.OrderByDescending(b => b.Year)
                        .ThenByDescending(b => b.Month)
                        .ThenByDescending(b => b.Id)
                        .First().Balance));
        }

        public async Task<List<Bill>> GetOpenBillsWithBalanceAsync()
        {
            return await _context.Bills.AsNoTracking()
                .Where(b => !b.IsCarriedOver &&
                    b.RentAmount + b.ElectricShare + b.WaterShare + b.ApplianceFee +
                    b.OtherCharges + b.LateFee + b.PreviousBalance - b.AmountPaid > 0)
                .ToListAsync();
        }

        public async Task<List<ChartItem>> GetBilledPeriodsAsync()
        {
            var periods = await _context.Bills
                .GroupBy(b => new { b.Year, b.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
                .ToListAsync();

            return periods
                .OrderByDescending(p => p.Year)
                .ThenByDescending(p => p.Month)
                .Select(p => new ChartItem
                {
                    Label = new DateTime(p.Year, p.Month, 1).ToString("MMMM yyyy"),
                    Value = p.Count
                })
                .ToList();
        }

        // ---------- How a room's monthly utilities are shared

        // Tenants who moved out during the month already paid their part on the final bill
        // (from the meter reading on move-out day). Only the rest of the room's cost is shared
        // by the other tenants, so the room's meter cost is always recovered exactly.
        private class RoomShare
        {
            public Room Room { get; set; } = new();
            public MeterReading? Reading { get; set; }
            public List<Bill> FinalBills { get; set; } = new();
            public Dictionary<int, int> TenantDays { get; set; } = new();

            public HashSet<int> MovedOutTenantIds => FinalBills.Select(b => b.TenantId).ToHashSet();
            public int SharedDays => TenantDays.Where(t => !MovedOutTenantIds.Contains(t.Key)).Sum(t => t.Value);

            public decimal MovedOutElectric => FinalBills.Sum(b => b.ElectricShare);
            public decimal MovedOutWater => FinalBills.Sum(b => b.WaterShare);
            public decimal ElectricLeft => Reading == null ? 0 : Math.Max(0, Reading.ElectricCost - MovedOutElectric);
            public decimal WaterLeft => Reading == null ? 0 : Math.Max(0, Reading.WaterCost - MovedOutWater);
            public decimal KwhLeft => Reading == null ? 0 : Math.Max(0, Reading.ElectricConsumption - FinalBills.Sum(b => b.ElectricUsage));
            public decimal WaterUsageLeft => Reading == null ? 0 : Math.Max(0, Reading.WaterConsumption - FinalBills.Sum(b => b.WaterUsage));
        }

        private async Task<RoomShare> GetRoomShareAsync(Room room, int year, int month)
        {
            var monthStart = new DateTime(year, month, 1);
            var monthEnd = monthStart.AddMonths(1);

            var bedIds = await _context.Beds
                .Where(b => b.RoomId == room.Id)
                .Select(b => b.Id)
                .ToListAsync();

            var stays = await _context.BedAssignments.AsNoTracking()
                .Where(a => bedIds.Contains(a.BedId) && a.StartDate < monthEnd && (a.EndDate == null || a.EndDate > monthStart))
                .ToListAsync();

            var share = new RoomShare
            {
                Room = room,
                Reading = await _context.MeterReadings.AsNoTracking()
                    .FirstOrDefaultAsync(r => r.RoomId == room.Id && r.Year == year && r.Month == month),
                FinalBills = await _context.Bills.AsNoTracking()
                    .Where(b => b.IsFinalBill && b.MoveOutRoomId == room.Id && b.Year == year && b.Month == month)
                    .ToListAsync()
            };

            foreach (var stay in stays)
            {
                share.TenantDays[stay.TenantId] = share.TenantDays.GetValueOrDefault(stay.TenantId) +
                    DaysInMonth(stay.StartDate, stay.EndDate, year, month);
            }

            return share;
        }

        public async Task<List<ReadingShareRow>> GetReadingSharesAsync(MeterReading reading)
        {
            var room = await _context.Rooms.AsNoTracking().FirstAsync(r => r.Id == reading.RoomId);
            var share = await GetRoomShareAsync(room, reading.Year, reading.Month);
            var names = await _context.Tenants.AsNoTracking()
                .ToDictionaryAsync(t => t.Id, t => t.FirstName + " " + t.LastName);
            var rows = new List<ReadingShareRow>();

            foreach (var item in share.TenantDays.Where(t => t.Value > 0))
            {
                var finalBill = share.FinalBills.FirstOrDefault(b => b.TenantId == item.Key);

                if (finalBill != null)
                {
                    rows.Add(new ReadingShareRow
                    {
                        TenantName = names.GetValueOrDefault(item.Key, "-"),
                        Days = item.Value,
                        ElectricAmount = finalBill.ElectricShare,
                        WaterAmount = finalBill.WaterShare,
                        Note = "Moved out. Charged on the final bill from the move-out meter reading."
                    });
                    continue;
                }

                decimal portion = share.SharedDays == 0 ? 0 : (decimal)item.Value / share.SharedDays;
                rows.Add(new ReadingShareRow
                {
                    TenantName = names.GetValueOrDefault(item.Key, "-"),
                    Days = item.Value,
                    Share = portion,
                    ElectricAmount = room.ElectricityIncluded ? 0 : Math.Round(share.ElectricLeft * portion, 2),
                    WaterAmount = room.WaterIncluded ? 0 : Math.Round(share.WaterLeft * portion, 2)
                });
            }

            return rows.OrderBy(r => r.TenantName).ToList();
        }

        // CREATE: Monthly bills
        public async Task<int> GenerateMonthlyBillsAsync(
            int year,
            int month,
            DateTime generatedOn,
            List<string> messages)
        {
            var monthStart = new DateTime(year, month, 1);
            var monthEnd = monthStart.AddMonths(1);
            int daysInMonth = DateTime.DaysInMonth(year, month);

            // Every stay that overlaps the month
            var stays = await _context.BedAssignments.AsNoTracking()
                .Where(a => a.StartDate < monthEnd && (a.EndDate == null || a.EndDate > monthStart))
                .ToListAsync();

            var beds = await _context.Beds.AsNoTracking().ToDictionaryAsync(b => b.Id);
            var billedTenantIds = await _context.Bills
                .Where(b => b.Year == year && b.Month == month)
                .Select(b => b.TenantId)
                .ToListAsync();
            var setting = await _settingService.GetSettingAsync();

            // How each room's utilities are shared this month
            var roomShares = new Dictionary<int, RoomShare>();
            foreach (var room in await _context.Rooms.AsNoTracking().ToListAsync())
            {
                var share = await GetRoomShareAsync(room, year, month);
                roomShares[room.Id] = share;

                if (share.TenantDays.Values.Sum() > 0 && share.Reading == null)
                {
                    messages.Add($"Room {room.RoomNumber} has no meter reading for this month, so its utilities were not included.");
                }
            }

            var created = new List<(Bill Bill, Tenant Tenant)>();

            foreach (var tenantId in stays.Select(s => s.TenantId).Distinct())
            {
                if (billedTenantIds.Contains(tenantId))
                {
                    continue;
                }

                var tenant = await _context.Tenants.FindAsync(tenantId);
                if (tenant == null)
                {
                    continue;
                }

                var lines = new List<string>();
                var bill = new Bill
                {
                    TenantId = tenant.Id,
                    Year = year,
                    Month = month,
                    DaysInMonth = daysInMonth,
                    DueDate = GetDueDate(year, month, setting.DueDay),
                    DateGenerated = generatedOn
                };

                foreach (var stay in stays.Where(s => s.TenantId == tenantId).OrderBy(s => s.StartDate))
                {
                    int days = DaysInMonth(stay.StartDate, stay.EndDate, year, month);
                    if (days == 0)
                    {
                        continue;
                    }

                    var bed = beds[stay.BedId];
                    var share = roomShares[bed.RoomId];

                    // 1. Rent for the days stayed in this bed
                    decimal rent = Math.Round(bed.MonthlyRate * days / daysInMonth, 2);
                    bill.RentAmount += rent;
                    bill.DaysStayed += days;
                    lines.Add($"Rent, Room {share.Room.RoomNumber} {bed.BedLabel}: ₱{bed.MonthlyRate:N2} × {days}/{daysInMonth} days = ₱{rent:N2}");

                    // 2. Share of the room's electricity and water, based on days stayed
                    AddUtilityShare(bill, lines, share, days);
                }

                // 3. Monthly fee for appliances (rice cooker, hair dryer...), based on days stayed
                if (tenant.ApplianceFee > 0 && bill.DaysStayed > 0)
                {
                    int feeDays = Math.Min(bill.DaysStayed, daysInMonth);
                    bill.ApplianceFee = Math.Round(tenant.ApplianceFee * feeDays / daysInMonth, 2);
                    lines.Add($"Appliance fee ({tenant.ApplianceNotes}): ₱{tenant.ApplianceFee:N2} × {feeDays}/{daysInMonth} days = ₱{bill.ApplianceFee:N2}");
                }

                // 4. Unpaid balance from the last bill, with a late fee if it is already past due
                await AddPreviousBalanceAsync(bill, lines, setting.LateFee);

                bill.Breakdown = string.Join("\n", lines);
                _context.Bills.Add(bill);
                created.Add((bill, tenant));
            }

            await _context.SaveChangesAsync();

            foreach (var item in created)
            {
                await _notificationService.SendToTenantAsync(item.Tenant,
                    $"New bill for {item.Bill.PeriodName}",
                    $"Your bill is ₱{item.Bill.TotalAmount:N2}, due on {item.Bill.DueDate:MMMM d, yyyy}.",
                    $"/Portal/Bill/{item.Bill.Id}",
                    generatedOn);
            }

            return created.Count;
        }

        private static void AddUtilityShare(Bill bill, List<string> lines, RoomShare share, int days)
        {
            var room = share.Room;
            var reading = share.Reading;

            if (reading == null)
            {
                lines.Add($"No meter reading for Room {room.RoomNumber} yet. Utilities not included.");
                return;
            }

            if (share.SharedDays == 0)
            {
                return;
            }

            decimal portion = (decimal)days / share.SharedDays;
            string yourShare = $"your share {days} of {share.SharedDays} occupant-days ({portion:P1})";

            if (room.ElectricityIncluded)
            {
                lines.Add($"Electricity, Room {room.RoomNumber}: included in rent.");
            }
            else
            {
                decimal amount = Math.Round(share.ElectricLeft * portion, 2);
                bill.ElectricShare += amount;
                bill.ElectricUsage += Math.Round(share.KwhLeft * portion, 2);

                string movedOut = share.MovedOutElectric > 0
                    ? $", less ₱{share.MovedOutElectric:N2} paid by tenants who moved out = ₱{share.ElectricLeft:N2}"
                    : "";
                lines.Add($"Electricity, Room {room.RoomNumber}: {reading.ElectricConsumption:N0} kWh × ₱{reading.ElectricRate:N2} = ₱{reading.ElectricCost:N2}{movedOut}; {yourShare} = ₱{amount:N2}");
            }

            if (room.WaterIncluded)
            {
                lines.Add($"Water, Room {room.RoomNumber}: included in rent.");
            }
            else
            {
                decimal amount = Math.Round(share.WaterLeft * portion, 2);
                bill.WaterShare += amount;
                bill.WaterUsage += Math.Round(share.WaterUsageLeft * portion, 2);

                string movedOut = share.MovedOutWater > 0
                    ? $", less ₱{share.MovedOutWater:N2} paid by tenants who moved out = ₱{share.WaterLeft:N2}"
                    : "";
                lines.Add($"Water, Room {room.RoomNumber}: {reading.WaterConsumption:N0} cu. m. × ₱{reading.WaterRate:N2} = ₱{reading.WaterCost:N2}{movedOut}; {yourShare} = ₱{amount:N2}");
            }
        }

        // Moves the unpaid balance of the tenant's last bill into the new bill.
        // The old bill is closed (carried over) and is saved together with the new bill.
        private async Task AddPreviousBalanceAsync(Bill bill, List<string> lines, decimal lateFee)
        {
            var previous = await GetLatestOpenBillAsync(bill.TenantId);

            if (previous == null || previous.Balance <= 0)
            {
                return;
            }

            // never carry a balance from a newer bill into an older one
            if (previous.Year * 100 + previous.Month > bill.Year * 100 + bill.Month)
            {
                return;
            }

            bill.PreviousBalance = previous.Balance;
            lines.Add($"Unpaid balance from {previous.PeriodName} ({previous.BillNumber}): ₱{previous.Balance:N2}");

            if (lateFee > 0 && DateTime.Today > previous.DueDate)
            {
                bill.LateFee = lateFee;
                lines.Add($"Late fee (balance not paid by {previous.DueDate:MMM d, yyyy}): ₱{lateFee:N2}");
            }

            previous.IsCarriedOver = true;
            previous.UpdatedAt = DateTime.UtcNow;
        }

        // ---------- Move-out

        public async Task<MoveOutUtilities> GetMoveOutUtilitiesAsync(MoveOutViewModel model, bool calculate)
        {
            var result = new MoveOutUtilities();
            var moveOutDate = model.MoveOutDate.Date;
            int year = moveOutDate.Year, month = moveOutDate.Month;
            var monthStart = new DateTime(year, month, 1);

            var stay = await _context.BedAssignments.AsNoTracking()
                .FirstOrDefaultAsync(a => a.TenantId == model.TenantId && a.EndDate == null);
            if (stay == null)
            {
                result.Error = "This tenant has no current bed.";
                return result;
            }

            var bed = await _context.Beds.AsNoTracking().FirstAsync(b => b.Id == stay.BedId);
            var room = await _context.Rooms.AsNoTracking().FirstAsync(r => r.Id == bed.RoomId);
            var setting = await _settingService.GetSettingAsync();

            result.RoomId = room.Id;
            result.RoomNumber = room.RoomNumber;
            result.ElectricIncluded = room.ElectricityIncluded;
            result.WaterIncluded = room.WaterIncluded;
            result.ElectricRate = setting.ElectricRate;
            result.WaterRate = setting.WaterRate;

            if (room.ElectricityIncluded && room.WaterIncluded)
            {
                result.Mode = "Included";
                result.Lines.Add($"Electricity and water of Room {room.RoomNumber} are included in the rent.");
                return result;
            }

            // The monthly bill of this month was already made: its utilities are on that bill
            if (await _context.Bills.AnyAsync(b => b.TenantId == model.TenantId && b.Year == year && b.Month == month))
            {
                result.Mode = "AlreadyBilled";
                result.Lines.Add($"Utilities for {monthStart:MMMM yyyy} are already on the monthly bill.");
                return result;
            }

            var share = await GetRoomShareAsync(room, year, month);
            decimal electricCost, waterCost, kwh, cubicMeters;
            int myDays, allDays;
            string source;

            if (share.Reading != null)
            {
                // This month was already read: use that reading.
                // The leaving tenant's days only count until the move-out date.
                result.Mode = "MonthReading";
                if (!calculate) return result;

                int fullMonthDays = share.TenantDays.GetValueOrDefault(model.TenantId);
                myDays = OverlapDays(stay.StartDate, moveOutDate, monthStart, monthStart.AddMonths(1));
                allDays = share.SharedDays - fullMonthDays + myDays;
                electricCost = share.ElectricLeft;
                waterCost = share.WaterLeft;
                kwh = share.KwhLeft;
                cubicMeters = share.WaterUsageLeft;
                source = $"{monthStart:MMMM} reading";
            }
            else
            {
                var previous = await _context.MeterReadings.AsNoTracking()
                    .Where(r => r.RoomId == room.Id && (r.Year * 100 + r.Month) < (year * 100 + month))
                    .OrderByDescending(r => r.Year)
                    .ThenByDescending(r => r.Month)
                    .FirstOrDefaultAsync();

                if (previous == null)
                {
                    // No earlier reading to start from: the caretaker types the amounts
                    result.Mode = "Manual";
                    result.Electric = room.ElectricityIncluded ? 0 : model.FinalElectricCharge;
                    result.Water = room.WaterIncluded ? 0 : model.FinalWaterCharge;
                    if (result.Electric > 0) result.Lines.Add($"Final electricity (entered by the caretaker): ₱{result.Electric:N2}");
                    if (result.Water > 0) result.Lines.Add($"Final water (entered by the caretaker): ₱{result.Water:N2}");
                    return result;
                }

                result.Mode = "Readings";
                result.PreviousElectric = previous.ElectricCurrent;
                result.PreviousWater = previous.WaterCurrent;
                result.PreviousReadingDate = previous.ReadingDate;
                if (!calculate) return result;

                if (!room.ElectricityIncluded)
                {
                    if (model.ElectricReadingToday == null)
                    {
                        result.Error = "Please enter today's electric meter reading.";
                        return result;
                    }
                    if (model.ElectricReadingToday < previous.ElectricCurrent)
                    {
                        result.Error = $"Today's electric reading cannot be lower than the last reading ({previous.ElectricCurrent:N0} kWh).";
                        return result;
                    }
                }

                if (!room.WaterIncluded)
                {
                    if (model.WaterReadingToday == null)
                    {
                        result.Error = "Please enter today's water meter reading.";
                        return result;
                    }
                    if (model.WaterReadingToday < previous.WaterCurrent)
                    {
                        result.Error = $"Today's water reading cannot be lower than the last reading ({previous.WaterCurrent:N0} cu. m.).";
                        return result;
                    }
                }

                // Everyone's days in the room from the 1st until the move-out date
                var bedIds = await _context.Beds.Where(b => b.RoomId == room.Id).Select(b => b.Id).ToListAsync();
                var roomStays = await _context.BedAssignments.AsNoTracking()
                    .Where(a => bedIds.Contains(a.BedId))
                    .ToListAsync();

                myDays = roomStays.Where(a => a.TenantId == model.TenantId)
                    .Sum(a => OverlapDays(a.StartDate, a.EndDate, monthStart, moveOutDate));
                allDays = roomStays.Sum(a => OverlapDays(a.StartDate, a.EndDate, monthStart, moveOutDate));

                kwh = (model.ElectricReadingToday ?? previous.ElectricCurrent) - previous.ElectricCurrent;
                cubicMeters = (model.WaterReadingToday ?? previous.WaterCurrent) - previous.WaterCurrent;
                electricCost = Math.Round(kwh * setting.ElectricRate, 2);
                waterCost = Math.Round(cubicMeters * setting.WaterRate, 2);
                source = $"meters on {moveOutDate:MMM d} minus the {previous.ReadingDate:MMM d} reading";
            }

            decimal portion = allDays == 0 ? 0 : (decimal)myDays / allDays;
            string yourShare = $"your share {myDays} of {allDays} occupant-days ({portion:P1})";

            if (!room.ElectricityIncluded)
            {
                result.Electric = Math.Round(electricCost * portion, 2);
                result.ElectricUsage = Math.Round(kwh * portion, 2);
                result.Lines.Add($"Electricity, Room {room.RoomNumber} ({source}): {kwh:N0} kWh = ₱{electricCost:N2}; {yourShare} = ₱{result.Electric:N2}");
            }

            if (!room.WaterIncluded)
            {
                result.Water = Math.Round(waterCost * portion, 2);
                result.WaterUsage = Math.Round(cubicMeters * portion, 2);
                result.Lines.Add($"Water, Room {room.RoomNumber} ({source}): {cubicMeters:N0} cu. m. = ₱{waterCost:N2}; {yourShare} = ₱{result.Water:N2}");
            }

            return result;
        }

        // CREATE: Final bill on move-out. The tenant's stay must already be ended and saved.
        public async Task<Bill> CreateFinalBillAsync(
            Tenant tenant,
            MoveOutViewModel model,
            MoveOutUtilities utilities,
            int processedByUserId)
        {
            int year = model.MoveOutDate.Year;
            int month = model.MoveOutDate.Month;
            int daysInMonth = DateTime.DaysInMonth(year, month);
            var setting = await _settingService.GetSettingAsync();
            var lines = new List<string>();

            var bill = new Bill
            {
                TenantId = tenant.Id,
                Year = year,
                Month = month,
                DaysInMonth = daysInMonth,
                DueDate = model.MoveOutDate.Date,
                DateGenerated = model.MoveOutDate.Date,
                IsFinalBill = true,
                MoveOutRoomId = utilities.RoomId
            };

            bool alreadyBilled = await _context.Bills
                .AnyAsync(b => b.TenantId == tenant.Id && b.Year == year && b.Month == month);

            if (alreadyBilled)
            {
                lines.Add($"Rent for {bill.PeriodName} was already billed.");
            }
            else
            {
                var stays = await _context.BedAssignments.AsNoTracking()
                    .Where(a => a.TenantId == tenant.Id)
                    .OrderBy(a => a.StartDate)
                    .ToListAsync();
                var beds = await _context.Beds.AsNoTracking().ToDictionaryAsync(b => b.Id);
                var rooms = await _context.Rooms.AsNoTracking().ToDictionaryAsync(r => r.Id);

                foreach (var stay in stays)
                {
                    int days = DaysInMonth(stay.StartDate, stay.EndDate, year, month);
                    if (days == 0)
                    {
                        continue;
                    }

                    var bed = beds[stay.BedId];
                    decimal rent = Math.Round(bed.MonthlyRate * days / daysInMonth, 2);
                    bill.RentAmount += rent;
                    bill.DaysStayed += days;
                    lines.Add($"Rent, Room {rooms[bed.RoomId].RoomNumber} - {bed.BedLabel}: ₱{bed.MonthlyRate:N2} × {days}/{daysInMonth} days = ₱{rent:N2}");
                }

                if (tenant.ApplianceFee > 0 && bill.DaysStayed > 0)
                {
                    bill.ApplianceFee = Math.Round(tenant.ApplianceFee * bill.DaysStayed / daysInMonth, 2);
                    lines.Add($"Appliance fee: ₱{tenant.ApplianceFee:N2} × {bill.DaysStayed}/{daysInMonth} days = ₱{bill.ApplianceFee:N2}");
                }
            }

            bill.ElectricShare = utilities.Electric;
            bill.WaterShare = utilities.Water;
            bill.ElectricUsage = utilities.ElectricUsage;
            bill.WaterUsage = utilities.WaterUsage;
            lines.AddRange(utilities.Lines);

            bill.OtherCharges = model.DamageCharges;
            bill.OtherChargesDescription = model.DamageNotes;
            if (model.DamageCharges > 0)
            {
                lines.Add($"Damage / other charges ({model.DamageNotes}): ₱{model.DamageCharges:N2}");
            }

            await AddPreviousBalanceAsync(bill, lines, setting.LateFee);

            bill.Breakdown = string.Join("\n", lines);
            _context.Bills.Add(bill);
            await _context.SaveChangesAsync();

            // Deposit settlement: use the deposit to pay the final bill, refund the rest
            decimal applied = Math.Min(tenant.DepositPaid, Math.Max(0, bill.Balance));

            if (applied > 0)
            {
                var payment = new Payment
                {
                    ReceiptNumber = PaymentService.TemporaryReceiptNumber(),
                    TenantId = tenant.Id,
                    BillId = bill.Id,
                    PaymentFor = "Deposit Applied",
                    Amount = applied,
                    PaymentDate = model.MoveOutDate.Date,
                    Method = "Deposit",
                    ReceivedByUserId = processedByUserId,
                    Remarks = "Security deposit applied to the final bill",
                    CreatedAt = DateTime.UtcNow
                };

                _context.Payments.Add(payment);
                bill.AmountPaid += applied;
                await _context.SaveChangesAsync();

                payment.ReceiptNumber = PaymentService.FormatReceiptNumber(payment);
            }

            tenant.DepositApplied = applied;
            tenant.DepositRefund = tenant.DepositPaid - applied;
            await _context.SaveChangesAsync();

            return bill;
        }

        // UPDATE
        public async Task UpdateBillAsync(Bill bill)
        {
            bill.UpdatedAt = DateTime.UtcNow;
            _context.Bills.Update(bill);
            await _context.SaveChangesAsync();
        }

        // DELETE: only the newest bill, and only if nothing was paid on it
        public async Task<string?> DeleteBillAsync(int id)
        {
            var bill = await _context.Bills.FindAsync(id);
            if (bill == null)
            {
                return "Bill not found.";
            }

            if (bill.IsCarriedOver)
            {
                return "This bill was already carried over to a newer bill.";
            }

            if (await _context.Payments.AnyAsync(p => p.BillId == id))
            {
                return "This bill already has payments. Void the payments first.";
            }

            // re-open the bill whose balance was carried into this one
            if (bill.PreviousBalance > 0)
            {
                var carried = await _context.Bills
                    .Where(b => b.TenantId == bill.TenantId && b.IsCarriedOver && b.Id != bill.Id)
                    .OrderByDescending(b => b.Year)
                    .ThenByDescending(b => b.Month)
                    .ThenByDescending(b => b.Id)
                    .FirstOrDefaultAsync();

                if (carried != null)
                {
                    carried.IsCarriedOver = false;
                }
            }

            _context.Bills.Remove(bill);
            await _context.SaveChangesAsync();

            // Notifications about this bill no longer link to it
            await _notificationService.ClearLinkAsync($"/Portal/Bill/{id}");
            return null;
        }

        public async Task<int> SendReminderAsync(int billId)
        {
            var bill = await GetBillByIdAsync(billId);
            if (bill == null)
            {
                return 0;
            }

            var tenant = await _context.Tenants.FindAsync(bill.TenantId);
            if (tenant == null)
            {
                return 0;
            }

            bill.LastReminderSent = DateTime.Now;
            await _context.SaveChangesAsync();

            return await _notificationService.SendToTenantAsync(tenant,
                "Overdue balance reminder",
                $"You have an overdue balance of ₱{bill.OverdueAmount:N2} (total balance ₱{bill.Balance:N2}). Please pay as soon as possible to avoid more late fees.",
                $"/Portal/Bill/{bill.Id}");
        }

        // All charges and payments of a tenant with a running balance
        public async Task<List<LedgerEntry>> GetLedgerAsync(int tenantId)
        {
            var entries = new List<LedgerEntry>();

            foreach (var bill in await GetBillsByTenantAsync(tenantId))
            {
                entries.Add(new LedgerEntry
                {
                    Date = bill.DateGenerated,
                    Description = bill.IsFinalBill ? $"Final bill ({bill.PeriodName})" : $"Bill for {bill.PeriodName}",
                    Reference = bill.BillNumber,
                    Charge = bill.CurrentCharges
                });
            }

            var payments = await _context.Payments.AsNoTracking()
                .Where(p => p.TenantId == tenantId && p.BillId != null)
                .ToListAsync();

            foreach (var payment in payments)
            {
                entries.Add(new LedgerEntry
                {
                    Date = payment.PaymentDate,
                    Description = payment.Method == "Deposit" ? "Deposit applied" : $"Payment ({payment.Method})",
                    Reference = payment.ReceiptNumber,
                    Payment = payment.Amount
                });
            }

            entries = entries
                .OrderBy(e => e.Date)
                .ThenByDescending(e => e.Charge)
                .ToList();

            decimal balance = 0;
            foreach (var entry in entries)
            {
                balance += entry.Charge - entry.Payment;
                entry.RunningBalance = balance;
            }

            return entries;
        }
    }
}
