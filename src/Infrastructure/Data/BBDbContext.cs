using Application.Abstractions.Data;
using Domain.Models;
using Infrastructure.Authentication;
using Infrastructure.DomainEvents;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Infrastructure.Data;

public class BBDbContext(
    DbContextOptions<BBDbContext> options,
    IDomainEventsDispatcher domainEventsDispatcher) 
    : IdentityDbContext<
          ApplicationUser, 
          ApplicationRole, 
          Guid,
          IdentityUserClaim<Guid>,
          ApplicationUserRole,
          IdentityUserLogin<Guid>,
          IdentityRoleClaim<Guid>,
          IdentityUserToken<Guid>>(options), 
      IApplicationDbContext
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<BudgetItem> BudgetItems => Set<BudgetItem>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(Schemas.Default);

        builder.ApplyConfigurationsFromAssembly(typeof(BBDbContext).Assembly);

        var identityAssembly = typeof(IdentityUser).Assembly; // Microsoft.Extensions.Identity.Stores
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            if (entityType.BaseType is not null || entityType.IsOwned()) continue; // root tables only

            var type = entityType.ClrType;
            while (type is not null && type.Assembly != identityAssembly)
                type = type.BaseType;

            if (type is not null)
                entityType.SetSchema(Schemas.Identity);
        }
    }


    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // When should you publish domain events?
        //
        // 1. BEFORE calling SaveChangesAsync
        //     - domain events are part of the same transaction
        //     - immediate consistency
        // 2. AFTER calling SaveChangesAsync
        //     - domain events are a separate transaction
        //     - eventual consistency
        //     - handlers can fail

        List<IDomainEvent> domainEvents = ExtractDomainEvents();
        int result = await base.SaveChangesAsync(cancellationToken);

        await PublishDomainEventsAsync(domainEvents);

        return result;
    }

    private async Task PublishDomainEventsAsync(IEnumerable<IDomainEvent> domainEvents)
    {
        await domainEventsDispatcher.DispatchAsync(domainEvents);
    }

    private List<IDomainEvent> ExtractDomainEvents()
    {
        var domainEvents = ChangeTracker
            .Entries<Entity>()
            .Select(entry => entry.Entity)
            .SelectMany(entity =>
            {
                List<IDomainEvent> domainEvents = entity.DomainEvents;

                entity.ClearDomainEvents();

                return domainEvents;
            })
            .ToList();
        return domainEvents;
    }
}