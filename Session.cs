using LibraryMS.Models;

namespace LibraryMS
{
    /// <summary>Holds the currently authenticated user for the lifetime of the session.</summary>
    public static class Session
    {
        public static UserModel? CurrentUser { get; set; }
        public static bool IsAdmin     => CurrentUser?.RoleName == "Admin";
        public static bool IsLibrarian => CurrentUser?.RoleName is "Admin" or "Librarian";
    }
}
