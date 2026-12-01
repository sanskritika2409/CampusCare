namespace CampusCare.Models;

public enum UserRole
{
    Student,
    Staff,
    Admin
}

public enum Priority
{
    Low,
    Medium,
    High,
    Urgent
}

public enum ComplaintStatus
{
    Raised,
    Assigned,
    InProgress,
    Resolved,
    Closed
}
