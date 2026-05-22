namespace LibraryMS.Models
{
    public class UserModel
    {
        public int    UserId      { get; set; }
        public string EmployeeId  { get; set; } = "";
        public string Username    { get; set; } = "";
        public string FirstName   { get; set; } = "";
        public string LastName    { get; set; } = "";
        public string Email       { get; set; } = "";
        public int    RoleId      { get; set; }
        public string RoleName    { get; set; } = "";
        public bool   IsActive    { get; set; }
        public string FullName    => $"{FirstName} {LastName}";
    }
}
