using Application.Abstractions.Authentication;
using Application.Users;
using Application.Users.Roles;
using Domain.Users;
using Infrastructure.Data;
using Infrastructure.DomainEvents;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using SharedKernel;

namespace Infrastructure.Authentication;
internal sealed class IdentityService(
    BBDbContext context,
    IDateTimeProvider dateTimeProvider,
    IDomainEventsDispatcher domainEventsDispatcher,
    UserManager<ApplicationUser> userManager,
    RoleManager<ApplicationRole> roleManager,
    SignInManager<ApplicationUser> signInManager,
    TokenProvider tokenProvider,
    IOptions<JwtOptions> jwtOptions) : IIdentityService
{
    public async Task<Result<TokenResponse>> LoginUser(
        string email,
        string password,
        bool rememberMe)
    {
        // rememberMe is intentionally unused; refresh token lifetime comes from JwtOptions.
        var normalizedEmail = userManager.NormalizeEmail(email);

        ApplicationUser? user = await UsersWithRoles()
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail);

        if (user is null)
            return Result.Failure<TokenResponse>(UserErrors.LoginFailed);

        // Verifies the password and tracks lockout without issuing a cookie.
        var check = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (check.IsLockedOut)
            return Result.Failure<TokenResponse>(UserErrors.LockedOut);
        if (!check.Succeeded)
            return Result.Failure<TokenResponse>(UserErrors.LoginFailed);

        var domainEvents = new List<UserLoggedInDomainEvent>() { new(user.Id, dateTimeProvider.UtcNow) };
        await domainEventsDispatcher.DispatchAsync(domainEvents);


        // Every login is its own session: a new family, independent of other devices.
        (string refreshToken, RefreshToken stored) = NewRefreshToken(user.Id, familyId: Guid.NewGuid());
        context.RefreshTokens.Add(stored);
        await context.SaveChangesAsync();

        return new TokenResponse(tokenProvider.Create(user), refreshToken);
    }

    public async Task<Result<Guid>> RegisterUser(
        string email,
        string password,
        bool enableNotifications)
    {
        var user = new ApplicationUser()
        {
            UserName = email,
            Email = email,
            EnableNotifications = enableNotifications
        };
        // UserManager shares this scoped context, so both writes commit or neither does:
        // a user can never exist without a role. If anything throws, disposing the
        // uncommitted transaction rolls it back.
        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync();

        var registrationResult = await userManager.CreateAsync(user, password);
        if (!registrationResult.Succeeded)
        {
            bool duplicate = registrationResult.Errors.Any(e =>
                e.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                       or nameof(IdentityErrorDescriber.DuplicateUserName));

            return Result.Failure<Guid>(duplicate
                ? UserErrors.EmailNotUnique
                : ToError(registrationResult));
        }

        var roleAssignResult = await userManager.AddToRoleAsync(user, RoleTypes.Member);
        if (!roleAssignResult.Succeeded)
        {
            await transaction.RollbackAsync();
            return Result.Failure<Guid>(UserErrors.RoleAssignmentFailed);
        }

        await transaction.CommitAsync();
        return user.Id;
    }

    public async Task<Result<UserResponse>> GetUserByEmail(string email)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user is not null
            ? new UserResponse()
            {
                Id = user.Id,
                Email = user.Email!
            }
            : Result.Failure<UserResponse>(UserErrors.NotFoundByEmail);

    }

    public async Task<Result<UserResponse>> GetUserById(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        return user is not null
            ? new UserResponse()
            {
                Id = user.Id,
                Email = user.Email!,
                PhoneNumber = user.PhoneNumber ?? string.Empty,
                EnableNotifications = user.EnableNotifications
            }
            : Result.Failure<UserResponse>(UserErrors.NotFoundById);
    }

    public async Task<Result<UserResponse>> UpdateUser(
        string userId,
        string phoneNumber,
        bool enableNotifications)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return Result.Failure<UserResponse>(UserErrors.NotFoundById);

        user.EnableNotifications = enableNotifications;

        // SetPhoneNumberAsync saves the whole user (including the flag above) and resets
        // PhoneNumberConfirmed; otherwise a plain update is enough.
        IdentityResult saved = user.PhoneNumber != phoneNumber
            ? await userManager.SetPhoneNumberAsync(user, phoneNumber)
            : await userManager.UpdateAsync(user);

        if (!saved.Succeeded)
            return Result.Failure<UserResponse>(ToError(saved));

        return new UserResponse()
        {
            Id = user.Id,
            Email = user.Email!,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            EnableNotifications = user.EnableNotifications
        };
    }

    /// <summary>
    /// Redeems a refresh token: rotates it (the presented token is revoked and replaced in
    /// the same family) and issues a new access token.
    /// <list type="bullet">
    /// <item>Unknown or expired token: rejected.</item>
    /// <item>Already revoked token: a replay of a rotated or logged-out token, which means it
    /// leaked. The whole family is revoked so the thief and the victim are both signed out
    /// of that session.</item>
    /// <item>User locked out: rejected, so a lockout also stops sessions that already exist.</item>
    /// </list>
    /// Every rejection returns the same error so callers learn nothing about which case applied.
    /// </summary>
    public async Task<Result<TokenResponse>> LoginWithRefreshTokenCommand(string RefreshToken)
    {
        DateTime now = dateTimeProvider.UtcNow;
        string presentedHash = TokenProvider.HashRefreshToken(RefreshToken ?? string.Empty);

        RefreshToken? presented = await context.RefreshTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.TokenHash == presentedHash);

        if (presented is null || presented.ExpiresOnUtc <= now)
            return Result.Failure<TokenResponse>(UserErrors.InvalidRefreshToken);

        if (presented.RevokedOnUtc is not null)
        {
            await RevokeFamilyAsync(presented.FamilyId, now);
            return Result.Failure<TokenResponse>(UserErrors.InvalidRefreshToken);
        }

        ApplicationUser? user = await UsersWithRoles()
            .FirstOrDefaultAsync(u => u.Id == presented.UserId);
        if (user is null || await userManager.IsLockedOutAsync(user))
            return Result.Failure<TokenResponse>(UserErrors.InvalidRefreshToken);

        (string replacementToken, RefreshToken replacement) = NewRefreshToken(user.Id, presented.FamilyId);

        await using (IDbContextTransaction transaction = await context.Database.BeginTransactionAsync())
        {
            // Claim the presented token atomically. If a concurrent request already rotated it,
            // zero rows match: treat that exactly like a replay.
            int claimed = await context.RefreshTokens
                .Where(r => r.Id == presented.Id && r.RevokedOnUtc == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.RevokedOnUtc, now)
                    .SetProperty(r => r.ReplacedById, replacement.Id));

            if (claimed == 0)
            {
                await transaction.RollbackAsync();
                await RevokeFamilyAsync(presented.FamilyId, now);
                return Result.Failure<TokenResponse>(UserErrors.InvalidRefreshToken);
            }

            context.RefreshTokens.Add(replacement);
            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        return new TokenResponse(tokenProvider.Create(user), replacementToken);
    }

    /// <summary>
    /// Ends the session the token belongs to by revoking its whole family. Only the caller's
    /// own tokens match; anything else is a silent no-op.
    /// </summary>
    public async Task<Result> RevokeRefreshToken(Guid userId, string refreshToken)
    {
        string hash = TokenProvider.HashRefreshToken(refreshToken ?? string.Empty);

        Guid? familyId = await context.RefreshTokens
            .Where(r => r.UserId == userId && r.TokenHash == hash)
            .Select(r => (Guid?)r.FamilyId)
            .FirstOrDefaultAsync();

        if (familyId is { } family)
        {
            await RevokeFamilyAsync(family, dateTimeProvider.UtcNow);
        }

        return Result.Success();
    }

    /// <summary>Ends every session belonging to the user.</summary>
    public async Task<Result> RevokeRefreshTokens(Guid userId)
    {
        DateTime now = dateTimeProvider.UtcNow;
        await context.RefreshTokens
            .Where(r => r.UserId == userId && r.RevokedOnUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RevokedOnUtc, now));

        return Result.Success();
    }

    /// <summary>
    /// Maps a failed <see cref="IdentityResult"/> to an error the client can act on:
    /// a concurrent edit is a 409; anything else (weak password, invalid email, ...) is a
    /// 400 listing each of Identity's reasons.
    /// </summary>
    private static Error ToError(IdentityResult result)
    {
        if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
        {
            return Error.Conflict(
                "Users.ConcurrencyFailure",
                "The user was changed by another request. Reload and try again.");
        }

        return new ValidationError(
            [.. result.Errors.Select(e => Error.Problem($"Users.{e.Code}", e.Description))]);
    }

    private IQueryable<ApplicationUser> UsersWithRoles() =>
        userManager.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role);

    private (string Token, RefreshToken Stored) NewRefreshToken(Guid userId, Guid familyId)
    {
        string token = TokenProvider.GenerateRefreshToken();
        DateTime now = dateTimeProvider.UtcNow;

        return (token, new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = TokenProvider.HashRefreshToken(token),
            FamilyId = familyId,
            CreatedOnUtc = now,
            ExpiresOnUtc = now.AddDays(jwtOptions.Value.RefreshTokenExpirationInDays)
        });
    }

    private Task<int> RevokeFamilyAsync(Guid familyId, DateTime now) =>
        context.RefreshTokens
            .Where(r => r.FamilyId == familyId && r.RevokedOnUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.RevokedOnUtc, now));

    public async Task<Result<List<RoleResponse>>> GetAllRoles()
    {
        var roles = await roleManager.Roles
            .Select(r => new { r.Id, r.Name })
            .ToListAsync();
        return roles.Select(r => new RoleResponse { RoleId = r.Id, RoleName = r.Name ?? string.Empty }).ToList()
            ?? [];
    }
    public async Task<Result<RoleResponse>> GetRoleById(Guid roleId)
    {
        var role = await roleManager.Roles
            .Where(r => r.Id == roleId)
            .Select(r => new { 
                r.Id, 
                r.Name })
            .SingleOrDefaultAsync();
        if (role is null)
            return Result.Failure<RoleResponse>(RoleErrors.NotFound(roleId));

        return new RoleResponse { 
            RoleId = role.Id, 
            RoleName = role.Name ?? string.Empty };
    }

    public Task<Result<Guid>> CreateRole(string name, string description)
    {
        var role = new ApplicationRole
        {
            Name = name
        };
        var result = roleManager.CreateAsync(role).Result;
        if (!result.Succeeded)
        {
            return Task.FromResult(Result.Failure<Guid>(RoleErrors.RoleNotCreated(name)));
        }
        return Task.FromResult(Result.Success(role.Id));
    }

    public Task<Result> UpdateRole(Guid roleId, string name, string description)
    {
        var role = roleManager.Roles.FirstOrDefault(r => r.Id == roleId);
        if (role is null)
        {
            return Task.FromResult(Result.Failure(RoleErrors.NotFound(roleId)));
        }

        role.Name = name;
        // role.Description = description; // Uncomment if description is to be updated

        var result = roleManager.UpdateAsync(role).Result;
        if (!result.Succeeded)
        {
            return Task.FromResult(Result.Failure(RoleErrors.RoleNotUpdated(name)));
        }

        return Task.FromResult(Result.Success());
    }

    public Task<Result> DeleteRole(Guid roleId)
    {
        var role = roleManager.Roles.FirstOrDefault(r => r.Id == roleId);
        if (role is null)
        {
            return Task.FromResult(Result.Failure(RoleErrors.NotFound(roleId)));
        }

        var result = roleManager.DeleteAsync(role).Result;
        if (!result.Succeeded)
        {
            return Task.FromResult(Result.Failure(RoleErrors.RoleNotDeleted(roleId)));
        }

        return Task.FromResult(Result.Success());
    }
}
