namespace NexScholar.Web.Models
{
    public class User
    {
        public int UserID { get; set; }
        public int RoleID { get; set; }
        public Role? Role { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
