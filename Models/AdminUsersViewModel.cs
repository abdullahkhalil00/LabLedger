namespace LabLedger.Models;

public class AdminUsersViewModel
{
    public List<AdminUserViewModel> Users { get; set; } = [];
    public List<string> AvailableRoles { get; set; } = [];

    public int StudentCount => Users.Count(user => user.Roles.Contains("User"));
    public int LabAssistantCount => Users.Count(user => user.Roles.Contains("LabAssistant"));
    public int AdministratorCount => Users.Count(user => user.Roles.Contains("Admin"));
}

public class AdminUserViewModel
{
    public string Id { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? UserName { get; set; }
    public string? RollNo { get; set; }
    public string? Department { get; set; }
    public string? Program { get; set; }
    public string? PhoneNumber { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool AppliedForLabAssistant { get; set; }
    public List<string> Roles { get; set; } = [];
    public string SelectedRole => Roles.FirstOrDefault() ?? "User";
}