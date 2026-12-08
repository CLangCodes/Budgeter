namespace SharedKernel;

public static class RoleErrors
{
    public static Error NotFound(Guid RoleId) => Error.NotFound(
        "Roles.NotFound",
        $"The Role with the Id = '{RoleId}' was not found");

    public static Error Unauthorized() => Error.Forbidden(
        "Roles.Unauthorized",
        "You are not authorized to perform this action.");
    
    public static Error RoleNotCreated(string roleName) => Error.Failure(
        "Roles.NotCreated",
        $"The Role '{roleName}' could not be created.");
    
    public static Error RoleNotUpdated(string roleName) => Error.Failure(
        "Roles.NotUpdated",
        $"The Role '{roleName}' could not be updated.");
    
    public static Error RoleNotDeleted(Guid roleId) => Error.Failure(
        "Roles.NotDeleted",
        $"The Role with the Id = '{roleId}' could not be deleted.");
    
}
