using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using BoardMate.Models;
using BoardMate.Services;
using BoardMate.ViewModels;

namespace BoardMate.Controllers
{
    [Authorize(Roles = Roles.Staff)]
    public class TenantsController : Controller
    {
        private readonly ITenantService _tenantService;
        private readonly IBedService _bedService;
        private readonly IUserService _userService;
        private readonly IBillingService _billingService;
        private readonly IPaymentService _paymentService;
        private readonly ISettingService _settingService;
        private readonly IRoomService _roomService;

        public TenantsController(
            ITenantService tenantService,
            IBedService bedService,
            IUserService userService,
            IBillingService billingService,
            IPaymentService paymentService,
            ISettingService settingService,
            IRoomService roomService)
        {
            _tenantService = tenantService;
            _bedService = bedService;
            _userService = userService;
            _billingService = billingService;
            _paymentService = paymentService;
            _settingService = settingService;
            _roomService = roomService;
        }

        // READ: Display tenants with search and pagination
        public async Task<IActionResult> Index(
            string searchTerm,
            string? status,
            bool archived = false,
            int page = 1)
        {
            const int pageSize = 10;
            if (page < 1)
            {
                page = 1;
            }

            var tenants = await _tenantService.GetTenantsAsync(
                searchTerm ?? string.Empty, status, archived, page, pageSize);
            var totalTenants = await _tenantService.GetTotalTenantsAsync(
                searchTerm ?? string.Empty, status, archived);

            var viewModel = new TenantListViewModel
            {
                Tenants = tenants,
                SearchTerm = searchTerm ?? string.Empty,
                Status = status,
                Archived = archived,
                Balances = await _billingService.GetOutstandingBalancesAsync(),
                BedNames = await _bedService.GetBedNamesAsync(),
                CurrentPage = page,
                PageSize = pageSize,
                TotalTenants = totalTenants,
                TotalPages = (int)Math.Ceiling(totalTenants / (double)pageSize)
            };
            return View(viewModel);
        }

        // READ: Display one tenant
        public async Task<IActionResult> Details(int id)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(id);
            if (tenant == null)
            {
                return NotFound();
            }

            ViewBag.History = await _tenantService.GetStayHistoryAsync(id);
            ViewBag.Bills = await _billingService.GetBillsByTenantAsync(id);
            ViewBag.Payments = await _paymentService.GetPaymentsByTenantAsync(id);
            ViewBag.Balance = await _billingService.GetOutstandingBalanceAsync(id);
            ViewBag.BedNames = await _bedService.GetBedNamesAsync();
            ViewBag.TenantUser = tenant.UserId == null ? null : await _userService.GetUserByIdAsync(tenant.UserId.Value);
            ViewBag.GuardianUser = tenant.GuardianUserId == null ? null : await _userService.GetUserByIdAsync(tenant.GuardianUserId.Value);
            return View(tenant);
        }

        // CREATE: Display the form (move in now or reserve a bed)
        [HttpGet]
        public async Task<IActionResult> Create(int? bedId)
        {
            var model = new TenantFormViewModel { BedId = bedId };

            if (bedId != null)
            {
                var bed = await _bedService.GetBedByIdAsync(bedId.Value);
                if (bed != null)
                {
                    model.DepositRequired = bed.MonthlyRate;
                }
            }

            await LoadListsAsync(model.BedId, null, null);
            return View(model);
        }

        // CREATE: Save the tenant
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TenantFormViewModel model)
        {
            if (model.BedId == null)
            {
                ModelState.AddModelError("BedId", "Please select a bed.");
            }

            if (!model.IsReservation && model.MoveInDate.Date > DateTime.Today)
            {
                ModelState.AddModelError("MoveInDate", "A move-in date in the future must be saved as a reservation.");
            }

            if (!ModelState.IsValid)
            {
                await LoadListsAsync(model.BedId, model.UserId, model.GuardianUserId);
                return View(model);
            }

            var tenant = new Tenant
            {
                BedId = model.BedId,
                MoveInDate = model.MoveInDate
            };
            CopyToTenant(model, tenant);

            string? error = await _tenantService.RegisterTenantAsync(tenant, model.IsReservation);
            if (error != null)
            {
                ModelState.AddModelError("BedId", error);
                await LoadListsAsync(model.BedId, model.UserId, model.GuardianUserId);
                return View(model);
            }

            string bedName = await _bedService.GetBedNameAsync(tenant.BedId);
            TempData["SuccessMessage"] = model.IsReservation
                ? $"{bedName} is now reserved for {tenant.FullName}."
                : $"{tenant.FullName} moved in to {bedName}.";
            return RedirectToAction(nameof(Details), new { id = tenant.Id });
        }

        // UPDATE: Display the edit form
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(id);
            if (tenant == null)
            {
                return NotFound();
            }

            var model = new TenantFormViewModel
            {
                Id = tenant.Id,
                FirstName = tenant.FirstName,
                LastName = tenant.LastName,
                Sex = tenant.Sex,
                ContactNumber = tenant.ContactNumber,
                Email = tenant.Email,
                HomeAddress = tenant.HomeAddress,
                TenantType = tenant.TenantType,
                School = tenant.School,
                Course = tenant.Course,
                GuardianName = tenant.GuardianName,
                GuardianRelationship = tenant.GuardianRelationship,
                GuardianContact = tenant.GuardianContact,
                DepositRequired = tenant.DepositRequired,
                ApplianceFee = tenant.ApplianceFee,
                ApplianceNotes = tenant.ApplianceNotes,
                UserId = tenant.UserId,
                GuardianUserId = tenant.GuardianUserId,
                Notes = tenant.Notes,
                MoveInDate = tenant.MoveInDate,
                Status = tenant.Status,
                BedName = await _bedService.GetBedNameAsync(tenant.BedId)
            };

            await LoadListsAsync(null, tenant.UserId, tenant.GuardianUserId);
            return View(model);
        }

        // UPDATE: Save changes. Bed, status and deposit change only through move-in, transfer, move-out and payments.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, TenantFormViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var tenant = await _tenantService.GetTenantByIdAsync(id);
            if (tenant == null)
            {
                return NotFound();
            }

            bool hasBed = tenant.BedId != null &&
                (tenant.Status == TenantStatus.Active || tenant.Status == TenantStatus.Reserved);
            if (hasBed && !string.IsNullOrEmpty(model.Sex) && model.Sex != tenant.Sex)
            {
                string? roomError = await _tenantService.CheckRoomRuleAsync(model.Sex, tenant.BedId!.Value);
                if (roomError != null)
                {
                    ModelState.AddModelError("Sex", roomError + " Transfer the tenant first.");
                }
            }

            if (!ModelState.IsValid)
            {
                model.Status = tenant.Status;
                model.MoveInDate = tenant.MoveInDate;
                model.BedName = await _bedService.GetBedNameAsync(tenant.BedId);
                await LoadListsAsync(null, model.UserId, model.GuardianUserId);
                return View(model);
            }

            CopyToTenant(model, tenant);
            await _tenantService.UpdateTenantAsync(tenant);

            TempData["SuccessMessage"] = $"The record of {tenant.FullName} was updated.";
            return RedirectToAction(nameof(Details), new { id = tenant.Id });
        }

        // RESERVATION: Display the check-in form
        [HttpGet]
        public async Task<IActionResult> CheckIn(int id)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(id);
            if (tenant == null)
            {
                return NotFound();
            }

            if (tenant.Status != TenantStatus.Reserved)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            ViewBag.BedName = await _bedService.GetBedNameAsync(tenant.BedId);
            return View(tenant);
        }

        // RESERVATION: The tenant arrived and moves in
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckIn(int id, DateTime moveInDate)
        {
            if (moveInDate.Date > DateTime.Today)
            {
                TempData["ErrorMessage"] = "The move-in date cannot be in the future.";
                return RedirectToAction(nameof(CheckIn), new { id });
            }

            string? error = await _tenantService.CheckInAsync(id, moveInDate);
            SetResult(error, "The tenant has moved in.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // RESERVATION: Cancel and free the bed
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelReservation(int id)
        {
            string? error = await _tenantService.CancelReservationAsync(id);
            SetResult(error, "The reservation was cancelled and the bed is available again.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // TRANSFER: Display the form
        [HttpGet]
        public async Task<IActionResult> Transfer(int id)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(id);
            if (tenant == null)
            {
                return NotFound();
            }

            if (tenant.Status != TenantStatus.Active)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            var model = new TransferViewModel
            {
                TenantId = tenant.Id,
                TenantName = tenant.FullName,
                CurrentBed = await _bedService.GetBedNameAsync(tenant.BedId)
            };

            await LoadAvailableBedsAsync(tenant.Sex);
            return View(model);
        }

        // TRANSFER: Move the tenant to the new bed
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Transfer(TransferViewModel model)
        {
            if (ModelState.IsValid)
            {
                string? error = await _tenantService.TransferAsync(model);

                if (error == null)
                {
                    TempData["SuccessMessage"] = $"{model.TenantName} was transferred to {await _bedService.GetBedNameAsync(model.NewBedId)}.";
                    return RedirectToAction(nameof(Details), new { id = model.TenantId });
                }

                ModelState.AddModelError(string.Empty, error);
            }

            var transferring = await _tenantService.GetTenantByIdAsync(model.TenantId);
            await LoadAvailableBedsAsync(transferring?.Sex ?? "");
            return View(model);
        }

        // MOVE-OUT: Display the form
        [HttpGet]
        public async Task<IActionResult> MoveOut(int id)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(id);
            if (tenant == null)
            {
                return NotFound();
            }

            if (tenant.Status != TenantStatus.Active)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            var model = new MoveOutViewModel { TenantId = tenant.Id };
            await FillMoveOutInfoAsync(model, tenant);
            return View(model);
        }

        // MOVE-OUT: Final bill and deposit settlement
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveOut(MoveOutViewModel model)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(model.TenantId);
            if (tenant == null)
            {
                return NotFound();
            }

            if (model.MoveOutDate.Date > DateTime.Today.AddDays(31))
            {
                ModelState.AddModelError("MoveOutDate", "The move-out date is too far in the future.");
            }

            if (ModelState.IsValid)
            {
                string? error = await _tenantService.MoveOutAsync(model, User.GetUserId());

                if (error == null)
                {
                    TempData["SuccessMessage"] = $"{tenant.FullName} has moved out. Below is the final bill and deposit settlement.";
                    return RedirectToAction(nameof(Settlement), new { id = tenant.Id });
                }

                ModelState.AddModelError(string.Empty, error);
            }

            await FillMoveOutInfoAsync(model, tenant);
            return View(model);
        }

        // MOVE-OUT: Printable final bill and deposit settlement
        public async Task<IActionResult> Settlement(int id)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(id);
            if (tenant == null)
            {
                return NotFound();
            }

            var bills = await _billingService.GetBillsByTenantAsync(id);
            var finalBill = bills.FirstOrDefault(b => b.IsFinalBill);

            if (finalBill == null)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            ViewBag.Bill = finalBill;
            ViewBag.Payments = await _paymentService.GetPaymentsByBillAsync(finalBill.Id);
            ViewBag.LastBed = await _bedService.GetBedNameAsync(await _tenantService.GetLastBedIdAsync(id));
            ViewBag.Setting = await _settingService.GetSettingAsync();
            return View(tenant);
        }

        // LEDGER: All charges and payments with a running balance
        public async Task<IActionResult> Ledger(int id)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(id);
            if (tenant == null)
            {
                return NotFound();
            }

            ViewBag.Tenant = tenant;
            ViewBag.Setting = await _settingService.GetSettingAsync();
            return View(await _billingService.GetLedgerAsync(id));
        }

        // ARCHIVE: Hide a moved-out or cancelled tenant from the main list
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Archive(int id, bool archive)
        {
            string? error = await _tenantService.SetArchivedAsync(id, archive);
            SetResult(error, archive ? "The record was archived." : "The record was restored.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // DELETE: Display confirmation (owner only, when the tenant asks for it)
        [Authorize(Roles = Roles.Owner)]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(id);
            if (tenant == null)
            {
                return NotFound();
            }

            ViewBag.BillCount = (await _billingService.GetBillsByTenantAsync(id)).Count;
            ViewBag.PaymentCount = (await _paymentService.GetPaymentsByTenantAsync(id)).Count;
            return View(tenant);
        }

        // DELETE: Remove the tenant and all related records
        [Authorize(Roles = Roles.Owner)]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var tenant = await _tenantService.GetTenantByIdAsync(id);
            if (tenant == null)
            {
                return NotFound();
            }

            string name = tenant.FullName;
            await _tenantService.DeleteTenantAsync(id);
            TempData["SuccessMessage"] = $"The record of {name} was deleted.";
            return RedirectToAction(nameof(Index));
        }

        private void SetResult(string? error, string successMessage)
        {
            if (error == null)
            {
                TempData["SuccessMessage"] = successMessage;
            }
            else
            {
                TempData["ErrorMessage"] = error;
            }
        }

        // Only the profile fields on the form are copied to the tenant
        private static void CopyToTenant(TenantFormViewModel model, Tenant tenant)
        {
            tenant.FirstName = model.FirstName;
            tenant.LastName = model.LastName;
            tenant.Sex = model.Sex;
            tenant.ContactNumber = model.ContactNumber;
            tenant.Email = model.Email;
            tenant.HomeAddress = model.HomeAddress;
            tenant.TenantType = model.TenantType;
            tenant.School = model.School;
            tenant.Course = model.Course;
            tenant.GuardianName = model.GuardianName;
            tenant.GuardianRelationship = model.GuardianRelationship;
            tenant.GuardianContact = model.GuardianContact;
            tenant.DepositRequired = model.DepositRequired;
            tenant.ApplianceFee = model.ApplianceFee;
            tenant.ApplianceNotes = model.ApplianceNotes;
            tenant.UserId = model.UserId;
            tenant.GuardianUserId = model.GuardianUserId;
            tenant.Notes = model.Notes;
        }

        private async Task FillMoveOutInfoAsync(MoveOutViewModel model, Tenant tenant)
        {
            model.TenantName = tenant.FullName;
            model.BedName = await _bedService.GetBedNameAsync(tenant.BedId);
            model.MoveInDate = tenant.MoveInDate;
            model.DepositPaid = tenant.DepositPaid;
            model.OutstandingBalance = await _billingService.GetOutstandingBalanceAsync(tenant.Id);
            model.Utilities = await _billingService.GetMoveOutUtilitiesAsync(model, false);
        }

        private async Task LoadListsAsync(int? selectedBedId, int? userId, int? guardianUserId)
        {
            var bedNames = await _bedService.GetBedNamesAsync();
            var roomFor = (await _roomService.GetRoomsAsync()).ToDictionary(r => r.Id, r => r.Gender);
            var beds = (await _bedService.GetBedsAsync(null, null))
                .Where(b => b.Status == BedStatus.Available || b.Id == selectedBedId)
                .Select(b => new { b.Id, Name = $"{bedNames[b.Id]} ({roomFor[b.RoomId]}) - {b.BedType} - ₱{b.MonthlyRate:N2}/month" });
            ViewBag.BedList = new SelectList(beds, "Id", "Name", selectedBedId);

            var tenantUsers = await _userService.GetUsersAsync(Roles.Tenant);
            var guardianUsers = await _userService.GetUsersAsync(Roles.Guardian);
            ViewBag.TenantUsers = new SelectList(tenantUsers, "Id", "FullName", userId);
            ViewBag.GuardianUsers = new SelectList(guardianUsers, "Id", "FullName", guardianUserId);
            var allTenants = (await _tenantService.GetAllTenantsAsync())
                .OrderByDescending(t => !string.IsNullOrWhiteSpace(t.HomeAddress) || !string.IsNullOrWhiteSpace(t.School))
                .ThenByDescending(t => t.Id)
                .ToList();

            ViewBag.TenantUserData = tenantUsers.ToDictionary(u => u.Id.ToString(), u =>
            {
                var t = allTenants.FirstOrDefault(x => x.UserId == u.Id);
                return new
                {
                    u.FullName,
                    FirstName = t?.FirstName,
                    LastName = t?.LastName,
                    Email = u.Email ?? t?.Email,
                    ContactNumber = u.ContactNumber ?? t?.ContactNumber,
                    Sex = t?.Sex,
                    TenantType = t?.TenantType,
                    HomeAddress = t?.HomeAddress,
                    School = t?.School,
                    Course = t?.Course,
                    GuardianName = t?.GuardianName,
                    GuardianRelationship = t?.GuardianRelationship,
                    GuardianContact = t?.GuardianContact,
                    GuardianUserId = t?.GuardianUserId
                };
            });
            ViewBag.GuardianUserData = guardianUsers.ToDictionary(u => u.Id.ToString(), u =>
            {
                var t = allTenants.FirstOrDefault(x => x.GuardianUserId == u.Id);
                return new
                {
                    u.FullName,
                    u.Email,
                    ContactNumber = u.ContactNumber ?? t?.GuardianContact,
                    GuardianRelationship = t?.GuardianRelationship
                };
            });
        }

        // Available beds in rooms the tenant may use (rooms for the same sex, or mixed rooms)
        private async Task LoadAvailableBedsAsync(string sex)
        {
            var bedNames = await _bedService.GetBedNamesAsync();
            var roomFor = (await _roomService.GetRoomsAsync()).ToDictionary(r => r.Id, r => r.Gender);
            var beds = (await _bedService.GetAvailableBedsAsync())
                .Where(b => roomFor[b.RoomId] == "Mixed" || roomFor[b.RoomId] == sex)
                .Select(b => new { b.Id, Name = $"{bedNames[b.Id]} ({roomFor[b.RoomId]}) - {b.BedType} - ₱{b.MonthlyRate:N2}/month" })
                .OrderBy(b => b.Name);
            ViewBag.BedList = new SelectList(beds, "Id", "Name");
        }
    }
}
