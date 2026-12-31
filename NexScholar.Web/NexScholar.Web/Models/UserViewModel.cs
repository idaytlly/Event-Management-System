namespace NexScholar.Web.Models;

public class UserListItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "Participant";
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}