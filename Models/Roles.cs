namespace BoardMate.Models
{
    public static class Roles
    {
        public const string Owner = "Owner";
        public const string Caretaker = "Caretaker";
        public const string Tenant = "Tenant";
        public const string Guardian = "Guardian";

        // Used in [Authorize(Roles = Roles.Staff)]
        public const string Staff = "Owner,Caretaker";
        public const string Portal = "Tenant,Guardian";

        public static readonly string[] All = { Owner, Caretaker, Tenant, Guardian };
    }

    public static class BedStatus
    {
        public const string Available = "Available";
        public const string Reserved = "Reserved";
        public const string Occupied = "Occupied";

        public static readonly string[] All = { Available, Reserved, Occupied };
    }

    public static class TenantStatus
    {
        public const string Reserved = "Reserved";
        public const string Active = "Active";
        public const string MovedOut = "Moved Out";
        public const string Cancelled = "Cancelled";
    }

    public static class PaymentMethods
    {
        public static readonly string[] All = { "Cash", "GCash", "Maya", "Bank Transfer" };
    }
}
