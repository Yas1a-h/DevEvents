using DevEvents.Domain;

namespace DevEvents.API.Contracts.Users;

public class UpdateUserRoleRequest
{
    public UserRole Role { get; set; }
}
