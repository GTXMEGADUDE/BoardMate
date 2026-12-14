using Microsoft.EntityFrameworkCore;
using BoardMate.Models;
using BoardMate.Services;
using BoardMate.ViewModels;

namespace BoardMate.Data
{
    // Adds sample data the first time the system runs on an empty database.
    // The months are counted back from today so the data always looks current.
    //
    // The story (with today in December):
    //   Room 101  Male, 4 beds, electricity and water metered and shared.
    //             Juan, Mark and Paolo (moved in Oct 10), then Ramon (Nov 3). Full.
    //   Room 102  Female, 4 beds, "all-in": electricity and water included in the rent,
    //             so appliances like a rice cooker have a monthly fee (Angela).
    //             Kristine; Jasmine until she transferred to Room 201; Bea has a reservation.
    //   Room 201  Female, 6 beds, metered. Liza (moved out Nov 15) and Jasmine.
    //   Room 202  Semi-private for 2 working boarders, own CR and aircon.
    //             Water included, electricity metered because of the aircon. Carlo.
    //
    //   Everyone paid the September bills. In October, Mark paid only part of his bill
    //   and Paolo did not pay, so their November bills carry the balance and a late fee.
    public class DbSeeder
    {
        private readonly AppDbContext _context;
        private readonly IUserService _userService;
        private readonly IBillingService _billingService;
        private readonly IPaymentService _paymentService;
        private readonly ITenantService _tenantService;
        private readonly INotificationService _notificationService;

        public DbSeeder(
            AppDbContext context,
            IUserService userService,
            IBillingService billingService,
            IPaymentService paymentService,
            ITenantService tenantService,
            INotificationService notificationService)
        {
            _context = context;
            _userService = userService;
            _billingService = billingService;
            _paymentService = paymentService;
            _tenantService = tenantService;
            _notificationService = notificationService;
        }

        // First day of the month, "monthsAgo" months before this month
        private static DateTime MonthStart(int monthsAgo)
        {
            var today = DateTime.Today;
            return new DateTime(today.Year, today.Month, 1).AddMonths(-monthsAgo);
        }

        public async Task SeedAsync()
        {
            // Only seed an empty database
            if (await _context.Users.AnyAsync())
            {
                return;
            }

            var month3 = MonthStart(3);   // e.g. September
            var month2 = MonthStart(2);   // e.g. October
            var month1 = MonthStart(1);   // e.g. November

            // ---------- Settings
            _context.Settings.Add(new Setting
            {
                BoardingHouseName = "Casa Mindoro Boarding House",
                Address = "Brgy. Lalud, Calapan City, Oriental Mindoro",
                OwnerName = "Rosario Villareal",
                ContactNumber = "09175550101",
                ElectricRate = 12.50m,
                WaterRate = 35m,
                DueDay = 5,
                LateFee = 100,
                Curfew = "10:00 PM",
                HouseRules = "Visitors until 8:00 PM only. Keep rooms clean. Turn off lights and fans when leaving. Cooking only in the shared kitchen."
            });

            // ---------- User accounts
            var owner = await AddUser("Rosario Villareal", "owner", "owner123", Roles.Owner, "0917 555 0101");
            var caretaker = await AddUser("Ernesto Manalo", "caretaker", "care123", Roles.Caretaker, "0918 555 0102");
            var juanUser = await AddUser("Juan Dela Cruz", "juan", "tenant123", Roles.Tenant, "0919 555 0103");
            var angelaUser = await AddUser("Angela Santos", "angela", "tenant123", Roles.Tenant, "0920 555 0104");
            var maria = await AddUser("Maria Dela Cruz", "maria", "guardian123", Roles.Guardian, "0921 555 0105");
            var roberto = await AddUser("Roberto Santos", "roberto", "guardian123", Roles.Guardian, "0922 555 0106");
            var paoloUser = await AddUser("Paolo Reyes", "paolo", "tenant123", Roles.Tenant, "0923 555 0107");

            // ---------- Rooms
            var room101 = new Room { RoomNumber = "101", Floor = "Ground Floor", RoomType = "Bed Space", Gender = "Male", Capacity = 4, MonthlyRate = 1800, WifiIncluded = true, OtherInclusions = "Study table, electric fan", Description = "Two double-deck beds near the main door. Electricity and water are shared by the occupants based on the room's meters.", CreatedAt = DateTime.UtcNow };
            var room102 = new Room { RoomNumber = "102", Floor = "Ground Floor", RoomType = "Bed Space", Gender = "Female", Capacity = 4, MonthlyRate = 2200, WifiIncluded = true, WaterIncluded = true, ElectricityIncluded = true, OtherInclusions = "Study table, electric fan", Description = "Two double-deck beds beside the kitchen. All-in rate: electricity and water are included, so appliances such as rice cookers have a monthly fee.", CreatedAt = DateTime.UtcNow };
            var room201 = new Room { RoomNumber = "201", Floor = "Second Floor", RoomType = "Bed Space", Gender = "Female", Capacity = 6, MonthlyRate = 1500, WifiIncluded = true, Description = "Large room with three double-deck beds. Electricity and water are shared by the occupants based on the room's meters.", CreatedAt = DateTime.UtcNow };
            var room202 = new Room { RoomNumber = "202", Floor = "Second Floor", RoomType = "Semi-Private", Gender = "Male", Capacity = 2, MonthlyRate = 3500, WifiIncluded = true, WaterIncluded = true, OtherInclusions = "Own CR, aircon", Description = "Semi-private room for two working boarders, with its own CR and aircon. Water is included; electricity is metered because of the aircon.", CreatedAt = DateTime.UtcNow };
            _context.Rooms.AddRange(room101, room102, room201, room202);
            await _context.SaveChangesAsync();

            // ---------- Beds (upper bunks are a little cheaper)
            var b101A = NewBed(room101, "Bed A", "Double Deck (Lower)", 1800, BedStatus.Occupied);
            var b101B = NewBed(room101, "Bed B", "Double Deck (Upper)", 1700, BedStatus.Occupied);
            var b101C = NewBed(room101, "Bed C", "Double Deck (Lower)", 1800, BedStatus.Occupied);
            var b101D = NewBed(room101, "Bed D", "Double Deck (Upper)", 1700, BedStatus.Occupied);
            var b102A = NewBed(room102, "Bed A", "Double Deck (Lower)", 2200, BedStatus.Occupied);
            var b102B = NewBed(room102, "Bed B", "Double Deck (Upper)", 2100, BedStatus.Occupied);
            var b102C = NewBed(room102, "Bed C", "Double Deck (Lower)", 2200, BedStatus.Reserved);
            var b102D = NewBed(room102, "Bed D", "Double Deck (Upper)", 2100, BedStatus.Available);
            var b201A = NewBed(room201, "Bed A", "Double Deck (Lower)", 1500, BedStatus.Occupied);
            var b201B = NewBed(room201, "Bed B", "Double Deck (Upper)", 1400, BedStatus.Occupied);
            var b201C = NewBed(room201, "Bed C", "Double Deck (Lower)", 1500, BedStatus.Available);
            var b201D = NewBed(room201, "Bed D", "Double Deck (Upper)", 1400, BedStatus.Available);
            var b201E = NewBed(room201, "Bed E", "Double Deck (Lower)", 1500, BedStatus.Available);
            var b201F = NewBed(room201, "Bed F", "Double Deck (Upper)", 1400, BedStatus.Available);
            var b202A = NewBed(room202, "Bed A", "Single", 3500, BedStatus.Occupied);
            var b202B = NewBed(room202, "Bed B", "Single", 3500, BedStatus.Available);
            _context.Beds.AddRange(b101A, b101B, b101C, b101D, b102A, b102B, b102C, b102D,
                b201A, b201B, b201C, b201D, b201E, b201F, b202A, b202B);
            await _context.SaveChangesAsync();

            // ---------- Tenants. The required deposit is one month of the bed's rate.
            // Deposits are recorded below as payments, so every deposit has a receipt.
            var juan = new Tenant { FirstName = "Juan", Sex = "Male", LastName = "Dela Cruz", ContactNumber = "09195550103", Email = "juan@example.com", HomeAddress = "Brgy. Poblacion, Naujan, Oriental Mindoro", TenantType = "Student", School = "Mindoro State University", Course = "BS Information Technology", GuardianName = "Maria Dela Cruz", GuardianRelationship = "Mother", GuardianContact = "09215550105", BedId = b101A.Id, MoveInDate = month3, DepositRequired = 1800, Status = TenantStatus.Active, UserId = juanUser.Id, GuardianUserId = maria.Id };
            var mark = new Tenant { FirstName = "Mark", Sex = "Male", LastName = "Villanueva", ContactNumber = "09175550201", HomeAddress = "Brgy. Sta. Isabel, Pola, Oriental Mindoro", TenantType = "Student", School = "Divine Word College of Calapan", Course = "BS Criminology", GuardianName = "Lorna Villanueva", GuardianRelationship = "Mother", GuardianContact = "09175550202", BedId = b101B.Id, MoveInDate = month3, DepositRequired = 1700, Status = TenantStatus.Active };
            var paolo = new Tenant { FirstName = "Paolo", Sex = "Male", LastName = "Reyes", ContactNumber = "09235550107", Email = "paolo@example.com", HomeAddress = "Brgy. Malabo, Victoria, Oriental Mindoro", TenantType = "Student", School = "Mindoro State University", Course = "BS Civil Engineering", GuardianName = "Teresa Reyes", GuardianRelationship = "Aunt", GuardianContact = "09175550302", BedId = b101C.Id, MoveInDate = month2.AddDays(9), DepositRequired = 1800, Status = TenantStatus.Active, UserId = paoloUser.Id, Notes = "Promised to complete the deposit after his scholarship allowance arrives." };
            var ramon = new Tenant { FirstName = "Ramon", Sex = "Male", LastName = "Garcia", ContactNumber = "09275550901", HomeAddress = "Brgy. Libtong, Roxas, Oriental Mindoro", TenantType = "Student", School = "Divine Word College of Calapan", Course = "BS Business Administration", GuardianName = "Celia Garcia", GuardianRelationship = "Mother", GuardianContact = "09275550902", BedId = b101D.Id, MoveInDate = month1.AddDays(2), DepositRequired = 1700, Status = TenantStatus.Active };
            var angela = new Tenant { FirstName = "Angela", Sex = "Female", LastName = "Santos", ContactNumber = "09205550104", Email = "angela@example.com", HomeAddress = "Brgy. San Jose, Baco, Oriental Mindoro", TenantType = "Student", School = "Mindoro State University", Course = "BS Nursing", GuardianName = "Roberto Santos", GuardianRelationship = "Father", GuardianContact = "09225550106", BedId = b102A.Id, MoveInDate = month3, DepositRequired = 2200, ApplianceFee = 150, ApplianceNotes = "Rice cooker and hair dryer", Status = TenantStatus.Active, UserId = angelaUser.Id, GuardianUserId = roberto.Id };
            var kristine = new Tenant { FirstName = "Kristine", Sex = "Female", LastName = "Mendoza", ContactNumber = "09155550501", HomeAddress = "Brgy. Lumangbayan, Calapan City", TenantType = "Working", School = "Calapan City Hall", Course = "Administrative Aide", GuardianName = "Edgar Mendoza", GuardianRelationship = "Father", GuardianContact = "09155550502", BedId = b102B.Id, MoveInDate = month3, DepositRequired = 2100, Status = TenantStatus.Active };
            var jasmine = new Tenant { FirstName = "Jasmine", Sex = "Female", LastName = "Aquino", ContactNumber = "09165550601", HomeAddress = "Brgy. Wawa, Pinamalayan, Oriental Mindoro", TenantType = "Student", School = "Divine Word College of Calapan", Course = "BS Accountancy", GuardianName = "Lilia Aquino", GuardianRelationship = "Mother", GuardianContact = "09165550602", BedId = b201A.Id, MoveInDate = month3, DepositRequired = 2100, Status = TenantStatus.Active };
            var liza = new Tenant { FirstName = "Liza", Sex = "Female", LastName = "Fernandez", ContactNumber = "09195550801", HomeAddress = "Brgy. Poblacion, Socorro, Oriental Mindoro", TenantType = "Student", School = "Mindoro State University", Course = "BS Education", GuardianName = "Danilo Fernandez", GuardianRelationship = "Father", GuardianContact = "09195550802", BedId = b201B.Id, MoveInDate = month3, DepositRequired = 1400, Status = TenantStatus.Active };
            var carlo = new Tenant { FirstName = "Carlo", Sex = "Male", LastName = "Bautista", ContactNumber = "09185550701", HomeAddress = "Brgy. Bayanan, Bongabong, Oriental Mindoro", TenantType = "Working", School = "BPO Company, Calapan City", Course = "Customer Service Representative", GuardianName = "Nora Bautista", GuardianRelationship = "Mother", GuardianContact = "09185550702", BedId = b202A.Id, MoveInDate = month3, DepositRequired = 3500, Status = TenantStatus.Active };
            var bea = new Tenant { FirstName = "Bea", Sex = "Female", LastName = "Castillo", ContactNumber = "09265551001", HomeAddress = "Brgy. Dangay, Roxas, Oriental Mindoro", TenantType = "Student", School = "Mindoro State University", Course = "BS Psychology", GuardianName = "Arnel Castillo", GuardianRelationship = "Father", GuardianContact = "09265551002", BedId = b102C.Id, MoveInDate = MonthStart(0).AddDays(4), DepositRequired = 2200, Status = TenantStatus.Reserved, Notes = "Reserved through her father. Paid part of the deposit to hold the bed." };
            var tenants = new[] { juan, mark, paolo, ramon, angela, kristine, jasmine, liza, carlo, bea };
            foreach (var tenant in tenants)
            {
                tenant.CreatedAt = DateTime.UtcNow;
            }
            _context.Tenants.AddRange(tenants);
            await _context.SaveChangesAsync();

            // ---------- Stays. Jasmine moved from Room 102 (all-in) to Room 201 in the middle of the month.
            _context.BedAssignments.AddRange(
                Stay(juan, b101A, month3, null, "Move-in"),
                Stay(mark, b101B, month3, null, "Move-in"),
                Stay(paolo, b101C, month2.AddDays(9), null, "Move-in"),
                Stay(ramon, b101D, month1.AddDays(2), null, "Move-in"),
                Stay(angela, b102A, month3, null, "Move-in"),
                Stay(kristine, b102B, month3, null, "Move-in"),
                Stay(jasmine, b102D, month3, month2.AddDays(15), "Move-in"),
                Stay(jasmine, b201A, month2.AddDays(15), null, "Transferred from Room 102 - Bed D. Wanted a lower bunk and a cheaper rate."),
                Stay(liza, b201B, month3, null, "Move-in"),
                Stay(carlo, b202A, month3, null, "Move-in"));

            // ---------- Meter readings (about 30-40 kWh and 4-5 cu. m. per student a month; more with an aircon).
            // Room 102 is all-in, but its meters are still read to watch the consumption.
            // November is read at the end of the month, after Liza moved out (see below).
            _context.MeterReadings.AddRange(
                Reading(room101, 3, 12450, 12522, 845, 854, caretaker),   // 2 occupants
                Reading(room101, 2, 12522, 12618, 854, 866, caretaker),   // Paolo arrived on the 10th
                Reading(room102, 3, 9820, 9938, 512, 526, caretaker),     // 3 occupants
                Reading(room102, 2, 9938, 10042, 526, 538, caretaker),    // Jasmine left on the 16th
                Reading(room201, 3, 5530, 5564, 301, 306, caretaker),     // Liza alone
                Reading(room201, 2, 5564, 5613, 306, 313, caretaker),     // Jasmine arrived on the 16th
                Reading(room202, 3, 2210, 2472, 150, 156, caretaker),     // Carlo, with aircon
                Reading(room202, 2, 2472, 2753, 156, 161, caretaker));

            // ---------- Notices
            _context.Notices.AddRange(
                new Notice { Title = "House Rules", Category = "House Rules", IsPinned = true, PostedByUserId = owner.Id, DatePosted = month3.AddDays(-3), Message = "1. Visitors are allowed only in the receiving area until 8:00 PM.\n2. Keep the rooms and the comfort rooms clean.\n3. Turn off lights and electric fans when leaving the room.\n4. Cooking is allowed only in the shared kitchen.\n5. Report any damage to the caretaker right away." },
                new Notice { Title = "Curfew is 10:00 PM", Category = "Curfew", IsPinned = true, PostedByUserId = owner.Id, DatePosted = month3.AddDays(-3), Message = "The main gate closes at 10:00 PM. Please inform the caretaker ahead of time if you will come home late because of school or work." },
                new Notice { Title = "Water interruption on Saturday", Category = "Maintenance", PostedByUserId = caretaker.Id, DatePosted = month1.AddDays(12), Message = "There will be no water from 8:00 AM to 12:00 NN this Saturday because of tank cleaning. Please store water the night before." },
                new Notice { Title = "Monthly bills are out", Category = "Payment Reminder", PostedByUserId = caretaker.Id, DatePosted = MonthStart(0), Message = "Bills for last month are now available in your BoardMate account. Please pay on or before the 5th to avoid the late fee." });

            // ---------- Room plans drawn by the owner
            _context.RoomPlans.AddRange(
                new RoomPlan { RoomId = room101.Id, WidthCm = 400, LengthCm = 500, UpdatedByUserId = owner.Id, CreatedAt = DateTime.UtcNow, ShapesJson = Room101Plan(b101A.Id, b101B.Id, b101C.Id, b101D.Id) },
                new RoomPlan { RoomId = room202.Id, WidthCm = 350, LengthCm = 450, UpdatedByUserId = owner.Id, CreatedAt = DateTime.UtcNow, ShapesJson = Room202Plan(b202A.Id, b202B.Id) });

            await _context.SaveChangesAsync();

            // ---------- From here on, everything goes through the same services the pages use,
            // in the order it happened, so receipts are numbered by date.
            var messages = new List<string>();
            _caretakerId = caretaker.Id;

            // Move-in day: deposits
            foreach (var tenant in new[] { juan, mark, angela, kristine, jasmine, liza, carlo })
            {
                await PayAsync(tenant, "Deposit", tenant.DepositRequired, month3, tenant.Id % 2 == 0 ? "GCash" : "Cash");
            }

            // September bills (generated Oct 1): everyone paid in full within the first days
            await _billingService.GenerateMonthlyBillsAsync(month3.Year, month3.Month, month3.AddMonths(1), messages);
            await PayAllAsync(month3, month3.AddMonths(1), new int[] { });

            // Paolo moved in on the 10th and paid only part of the deposit
            await PayAsync(paolo, "Deposit", 1000, paolo.MoveInDate, "Cash");

            // October bills (generated Nov 1): Mark paid only part, Paolo did not pay
            await _billingService.GenerateMonthlyBillsAsync(month2.Year, month2.Month, month2.AddMonths(1), messages);
            await PayAllAsync(month2, month2.AddMonths(1), new[] { mark.Id, paolo.Id });
            await PayAsync(ramon, "Deposit", ramon.DepositRequired, ramon.MoveInDate, "GCash");
            await PayAsync(mark, "Monthly Bill", 1000, month2.AddMonths(1).AddDays(4), "Cash");

            // Liza moved out on the 15th. The caretaker read Room 201's meters that day:
            // 27 kWh and 4 cu. m. since the October reading, shared by Liza and Jasmine for 14 days each.
            await _tenantService.MoveOutAsync(new MoveOutViewModel
            {
                TenantId = liza.Id,
                MoveOutDate = month1.AddDays(14),
                ElectricReadingToday = 5640,
                WaterReadingToday = 317
            }, caretaker.Id);

            // End of the month: November meter readings
            _context.MeterReadings.AddRange(
                Reading(room101, 1, 12618, 12746, 866, 882, caretaker),   // Ramon arrived on the 3rd
                Reading(room102, 1, 10042, 10128, 538, 548, caretaker),   // 2 occupants
                Reading(room201, 1, 5613, 5663, 313, 320, caretaker),     // Liza left on the 15th
                Reading(room202, 1, 2753, 3001, 161, 167, caretaker));
            await _context.SaveChangesAsync();

            // Bea reserved Room 102 Bed C and paid part of the deposit to hold it
            await PayAsync(bea, "Deposit", 1000, month1.AddDays(20), "GCash");

            // November bills were generated today. A few tenants already paid.
            await _billingService.GenerateMonthlyBillsAsync(month1.Year, month1.Month, MonthStart(0), messages);
            await PayFullAsync(carlo, DateTime.Today, "GCash");
            await PayFullAsync(kristine, DateTime.Today, "Cash");
            await PayAsync(juan, "Monthly Bill", 1500, DateTime.Today, "GCash");

            // Old notifications are already read
            await _notificationService.MarkOlderThanReadAsync(DateTime.Today.AddDays(-3));
        }

        private async Task<User> AddUser(string fullName, string username, string password, string role, string contact)
        {
            var user = new User
            {
                FullName = fullName,
                Username = username,
                Role = role,
                Email = username + "@example.com",
                ContactNumber = contact,
                IsActive = true
            };
            await _userService.CreateUserAsync(user, password);
            return user;
        }

        private static Bed NewBed(Room room, string label, string type, decimal rate, string status)
        {
            return new Bed
            {
                RoomId = room.Id,
                BedLabel = label,
                BedType = type,
                MonthlyRate = rate,
                Status = status,
                CreatedAt = DateTime.UtcNow
            };
        }

        private static BedAssignment Stay(Tenant tenant, Bed bed, DateTime start, DateTime? end, string remarks)
        {
            return new BedAssignment
            {
                TenantId = tenant.Id,
                BedId = bed.Id,
                StartDate = start,
                EndDate = end,
                Remarks = remarks
            };
        }

        private static MeterReading Reading(Room room, int monthsAgo,
            decimal electricPrevious, decimal electricCurrent, decimal waterPrevious, decimal waterCurrent, User recordedBy)
        {
            var month = MonthStart(monthsAgo);
            return new MeterReading
            {
                RoomId = room.Id,
                Year = month.Year,
                Month = month.Month,
                ReadingDate = month.AddMonths(1).AddDays(-1),
                ElectricPrevious = electricPrevious,
                ElectricCurrent = electricCurrent,
                ElectricRate = 12.50m,
                WaterPrevious = waterPrevious,
                WaterCurrent = waterCurrent,
                WaterRate = 35m,
                RecordedByUserId = recordedBy.Id,
                CreatedAt = DateTime.UtcNow
            };
        }

        // Pays every bill of the month in full during the first days of the next month
        private int _caretakerId;

        private async Task PayAllAsync(DateTime billMonth, DateTime firstPaymentDate, int[] skipTenantIds)
        {
            var bills = await _context.Bills.AsNoTracking()
                .Where(b => b.Year == billMonth.Year && b.Month == billMonth.Month && !b.IsFinalBill)
                .OrderBy(b => b.Id)
                .ToListAsync();

            int count = 0;
            foreach (var bill in bills.Where(b => !skipTenantIds.Contains(b.TenantId)))
            {
                var tenant = await _context.Tenants.FindAsync(bill.TenantId);
                if (tenant == null)
                {
                    continue;
                }

                // three tenants pay each day, so receipt numbers follow the dates
                await PayFullAsync(tenant, firstPaymentDate.AddDays(count / 3), count % 2 == 0 ? "Cash" : "GCash");
                count++;
            }
        }

        private async Task PayFullAsync(Tenant tenant, DateTime date, string method)
        {
            decimal balance = await _billingService.GetOutstandingBalanceAsync(tenant.Id);
            if (balance > 0)
            {
                await PayAsync(tenant, "Monthly Bill", balance, date, method);
            }
        }

        private async Task PayAsync(Tenant tenant, string paymentFor, decimal amount, DateTime date, string method)
        {
            // GCash reference numbers have 13 digits
            string? reference = method == "GCash"
                ? (1000000000000L + tenant.Id * 7919L * 1000L + date.DayOfYear * 37L + (long)amount).ToString()
                : null;

            await _paymentService.RecordPaymentAsync(new Payment
            {
                TenantId = tenant.Id,
                PaymentFor = paymentFor,
                Amount = amount,
                PaymentDate = date,
                Method = method,
                ReferenceNumber = reference,
                ReceivedByUserId = _caretakerId
            });
        }

        // Walls, door, window, two double-deck beds, niches, cabinets, study table, fan...
        private static string Room101Plan(int bedA, int bedB, int bedC, int bedD) => $$"""
            [
              {"id":"s1","type":"wall","x":200,"y":7.5,"w":400,"h":15,"r":0},
              {"id":"s2","type":"wall","x":200,"y":492.5,"w":400,"h":15,"r":0},
              {"id":"s3","type":"wall","x":7.5,"y":250,"w":15,"h":470,"r":0},
              {"id":"s4","type":"wall","x":392.5,"y":250,"w":15,"h":470,"r":0},
              {"id":"s5","type":"window","x":200,"y":7.5,"w":120,"h":15,"r":0},
              {"id":"s6","type":"door","x":230,"y":440,"w":90,"h":90,"r":0,"label":"Door"},
              {"id":"s7","type":"bunk","x":65,"y":120,"w":90,"h":195,"r":0,"bedId":{{bedA}},"bedId2":{{bedB}}},
              {"id":"s8","type":"bunk","x":65,"y":335,"w":90,"h":195,"r":0,"bedId":{{bedC}},"bedId2":{{bedD}}},
              {"id":"s9","type":"niche","x":372.5,"y":110,"w":80,"h":25,"r":90,"label":"Niche"},
              {"id":"s10","type":"niche","x":372.5,"y":200,"w":80,"h":25,"r":90,"label":"Niche"},
              {"id":"s11","type":"cabinet","x":362.5,"y":290,"w":80,"h":45,"r":90,"label":"Cabinet"},
              {"id":"s12","type":"cabinet","x":362.5,"y":375,"w":80,"h":45,"r":90,"label":"Cabinet"},
              {"id":"s13","type":"desk","x":220,"y":50,"w":110,"h":55,"r":0,"label":"Study Table"},
              {"id":"s14","type":"chair","x":220,"y":102,"w":45,"h":45,"r":0},
              {"id":"s15","type":"fan","x":230,"y":250,"w":50,"h":50,"r":0},
              {"id":"s16","type":"outlet","x":150,"y":25,"w":18,"h":18,"r":0},
              {"id":"s17","type":"light","x":230,"y":330,"w":30,"h":30,"r":0},
              {"id":"s18","type":"text","x":230,"y":180,"w":140,"h":30,"r":0,"label":"Room 101"}
            ]
            """;

        // Semi-private room with its own CR (toilet, sink), two single beds, wardrobe, desk and aircon
        private static string Room202Plan(int bedA, int bedB) => $$"""
            [
              {"id":"s1","type":"wall","x":175,"y":7.5,"w":350,"h":15,"r":0},
              {"id":"s2","type":"wall","x":175,"y":442.5,"w":350,"h":15,"r":0},
              {"id":"s3","type":"wall","x":7.5,"y":225,"w":15,"h":420,"r":0},
              {"id":"s4","type":"wall","x":342.5,"y":225,"w":15,"h":420,"r":0},
              {"id":"s5","type":"partition","x":52.5,"y":155,"w":75,"h":10,"r":0},
              {"id":"s6","type":"partition","x":165,"y":85,"w":10,"h":150,"r":0},
              {"id":"s7","type":"door","x":125,"y":115,"w":70,"h":70,"r":0},
              {"id":"s8","type":"toilet","x":45,"y":60,"w":40,"h":65,"r":0},
              {"id":"s9","type":"sink","x":115,"y":40,"w":50,"h":40,"r":0},
              {"id":"s10","type":"text","x":55,"y":125,"w":50,"h":24,"r":0,"label":"CR"},
              {"id":"s11","type":"bed","x":290,"y":120,"w":95,"h":190,"r":0,"bedId":{{bedA}}},
              {"id":"s12","type":"bed","x":290,"y":320,"w":95,"h":190,"r":0,"bedId":{{bedB}}},
              {"id":"s13","type":"aircon","x":215,"y":27,"w":80,"h":22,"r":0},
              {"id":"s14","type":"wardrobe","x":45,"y":270,"w":120,"h":55,"r":90,"label":"Wardrobe"},
              {"id":"s15","type":"door","x":60,"y":385,"w":90,"h":90,"r":90,"label":"Door"},
              {"id":"s16","type":"desk","x":170,"y":405,"w":110,"h":55,"r":0,"label":"Desk"},
              {"id":"s17","type":"chair","x":170,"y":360,"w":45,"h":45,"r":180},
              {"id":"s18","type":"niche","x":205,"y":200,"w":60,"h":25,"r":0,"label":"Niche"},
              {"id":"s19","type":"text","x":200,"y":260,"w":130,"h":28,"r":0,"label":"Room 202"}
            ]
            """;
    }
}
