# BoardMate

**Boarding House Room, Tenant, and Rent Payment Management System**, built with ASP.NET Core MVC (.NET 10) and MySQL 8.4 (Laragon).

It follows two guides:
- *How to Create ASP.Net Project* (Products sample): the MVC project setup and the CRUD pages.
- *ASP.NET Project with MySQL Database Guide* (Student Record sample): `AppDbContext`, services with interfaces, ViewModels, async controllers and EF Core migrations.

## Run the system

1. Open **Laragon** and click **Start All**, so MySQL runs on port 3306.
2. In **HeidiSQL** (Laragon → Menu → MySQL → HeidiSQL), create a database named `boardmate_db`.
3. In the terminal, inside `output\BoardMate`:

   ```
   dotnet tool restore
   dotnet restore
   dotnet build
   dotnet ef database update
   dotnet run
   ```

   `dotnet tool restore` installs the `dotnet ef` command for this project. You can also install it for the whole computer with `dotnet tool install --global dotnet-ef --version 10.0.12`.
4. Open the `http://localhost:...` link shown in the terminal.

On the first run, the system fills the empty database with sample data: rooms, beds, tenants, three months of meter readings, bills, payments and two room plans. If your MySQL `root` user has a password, put it in `appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Port=3306;Database=boardmate_db;User=root;Password=;"
}
```

| Role | Username | Password |
|---|---|---|
| Owner / Administrator | `owner` | `owner123` |
| Caretaker | `caretaker` | `care123` |
| Tenant | `juan` (also `angela`, `paolo`) | `tenant123` |
| Parent / Guardian | `maria` (also `roberto`) | `guardian123` |

To start over with fresh sample data: `dotnet ef database drop`, create `boardmate_db` again, then `dotnet ef database update` and `dotnet run`.

## How the project was created

```
dotnet new mvc -n BoardMate
cd BoardMate
dotnet add package Microsoft.VisualStudio.Web.CodeGeneration.Design
dotnet add package MySql.EntityFrameworkCore --version 10.0.12
dotnet add package Microsoft.EntityFrameworkCore.Design --version 10.0.12
dotnet restore
dotnet build
dotnet ef migrations add InitialCreate
dotnet ef migrations add AddTenantSexAndUserReferences
dotnet ef database update
```

## Project structure

| Folder | What is inside |
|---|---|
| `Models/` | Database entities: `User`, `Room`, `Bed`, `Tenant`, `BedAssignment`, `MeterReading`, `Bill`, `Payment`, `Notice`, `Notification`, `RoomPlan`, `Setting`, each with `CreatedAt` / `UpdatedAt` |
| `ViewModels/` | What each page needs: form ViewModels (`TenantFormViewModel`, `RoomFormViewModel`...) and list ViewModels with search and pagination (`TenantListViewModel`, `BillListViewModel`...) |
| `Data/` | `AppDbContext` (tables, unique indexes, foreign keys) and `DbSeeder` (sample data) |
| `Migrations/` | `InitialCreate` and `AddTenantSexAndUserReferences`, made by `dotnet ef migrations add` |
| `Services/` | One interface and one class per area, registered with `AddScoped` in `Program.cs`. For example, `ITenantService` / `TenantService` and `IBillingService` / `BillingService`. Controllers call these instead of using the database directly. |
| `Controllers/` | Async `Index`, `Details`, `Create`, `Edit`, `Delete` actions that receive their services through the constructor |
| `Views/` | One folder per controller |
| `wwwroot/js/roomplan.js` | The room plan designer and viewer |

### Rules the database enforces

These are enforced by unique indexes, not only by the forms:
- No two users with the same username.
- No two rooms with the same room number.
- No two beds with the same label in one room.
- One meter reading per room per month.
- Unique receipt numbers.
- One plan per room.

Foreign keys stop a room, bed or tenant from being deleted while bills or stays still use it.

Every reference to a user account is a real foreign key: who received a payment, recorded a meter reading, posted a notice or last saved a room plan. An account named on any of these cannot be deleted; deactivate it instead (untick **Active**).

### Other rules the system checks

- **Room "For".** A room for Male or Female only takes tenants of that sex; a Mixed room takes anyone. This is checked on move-in, reservation, check-in and transfer, and the transfer page only lists beds the tenant may use. A tenant's sex can't be changed while they're in a room that doesn't allow it, and a room's "For" can't be changed while it has tenants who don't match.
- **Move-out utilities.** On move-out day the caretaker enters the room's meter readings. The leaving tenant pays a share of what was used since the last monthly reading, based on the days each occupant stayed. At month end, the other occupants share only what is left, so the room's meter cost is always recovered exactly.
  - If the month was already read, that reading is used.
  - If the room has no earlier reading, the caretaker types the amounts.
- **Room plan bed links.** A bed shape can only link to a bed of the same room, and each bed only once. When a bed is deleted or moved to another room, it is removed from the drawing.
- **Notification links.** When a bill, receipt or notice is deleted, notifications that pointed to it no longer link to it.

## Features (from the concept paper)

| # | Key feature | Where |
|---|---|---|
| 1 | Registration and role-based access (Owner, Caretaker, Tenant, Parent/Guardian) | `Account`, `Users` |
| 2 | Room and bed space CRUD, capacity, rates, inclusions, room map | `Rooms`, `Beds`, `Rooms/Map` |
| 3 | Tenant records, reservations, check-in, room transfer, move-out with final bill and deposit settlement, archive and delete | `Tenants` |
| 4 | Monthly meter readings; cost shared by days each occupant stayed | `MeterReadings`, `BillingService` |
| 5 | Automatic monthly billing: rent, utility share, appliance fee, other charges, late fee, carried-over balance | `Bills/Generate` |
| 6 | Full or partial payments (Cash, GCash, Maya, bank), printable receipts, tenant ledger | `Payments`, `Tenants/Ledger` |
| 7 | Overdue list, reminders to tenant and parent/guardian, notices (house rules, curfew) | `Bills/Overdue`, `Notices`, `Notifications` |
| 8 | Dashboard: occupancy chart, vacant beds, collections, past-due accounts, total due | `Home/Index` |
| 9 | Income, occupancy, collections and balances reports, monthly and yearly | `Reports` |
| + | **Room plan designer**: the landlord draws the room with shapes | `RoomPlans/Edit` |

Tenants and parents/guardians get their own portal (`Portal`) with their bed on the room plan, bills, statement, receipts, notices and their electricity and water use.

## Room plan designer

Owner: **Rooms → Rooms & Room Plans → Draw Plan** (or **Edit Room Plan** on a room's page).

- **Shapes:** wall, partition, door, window, floor area, stairs, single bed, double-deck bed, niche, cabinet, wardrobe, shelf, locker, study table, round table, chair, toilet, sink, shower, electric fan, aircon, refrigerator, outlet, light, text label, rectangle, circle.
- **Adding shapes:** click a shape to add it, or drag it onto the room. Drag a shape to move it, use the square handles to resize it and the round handle to rotate it. You can also change the label, size, position, rotation and color in the panel on the right.
- **Units:** sizes are in centimeters. The grid has 10 cm squares and 1 m lines, and shapes snap every 5 cm (hold **Alt** to move freely).
- **Shortcuts:** **Del** deletes, **R** rotates 90°, the arrow keys move, **Ctrl+D** duplicates, **Ctrl+Z / Ctrl+Y** undo and redo, and **Ctrl + mouse wheel** zooms.
- **Linking beds:** link each bed shape to its bed record. A double-deck bed has a lower and an upper bed. Linked beds are colored on every plan: green is available, amber is reserved, red is occupied, and blue is "Your bed" in the tenant portal.
- **Saving:** the drawing is saved as JSON in the `RoomPlans` table and shows on the room page, the room map and the tenant portal.

## Notes

- **PDF:** use *Print / Save as PDF* on bills, receipts, statements and reports.
- **Excel:** *Export to Excel (CSV)* downloads a file that opens in Excel.
- Reminders and alerts appear inside BoardMate (the bell icon). No SMS or email is sent.
