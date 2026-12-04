namespace Application.Users.Roles;

public sealed record RoleResponse
{
    public Guid RoleId { get; init; } = Guid.Empty;
    public string RoleName { get; init; } = string.Empty;
}