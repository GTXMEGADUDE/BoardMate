using BoardMate.Models;
using System.Security.Claims;

namespace BoardMate
{
    // Short helpers to read the logged-in user (User.GetUserId(), User.IsStaff()...)
    public static class UserClaims
    {
        public static int GetUserId(this ClaimsPrincipal user)
        {
            var value = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(value, out int id) ? id : 0;
        }

        public static string GetUsername(this ClaimsPrincipal user) => user.Identity?.Name ?? string.Empty;

        public static string GetFullName(this ClaimsPrincipal user) =>
            user.FindFirst("FullName")?.Value ?? user.GetUsername();

        public static string GetRole(this ClaimsPrincipal user) =>
            user.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;

        public static bool IsStaff(this ClaimsPrincipal user) =>
            user.IsInRole(Roles.Owner) || user.IsInRole(Roles.Caretaker);
    }
}
