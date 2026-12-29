using Domain.Users;
using Microsoft.Extensions.Logging;
using SharedKernel;

namespace Application.Users.Login;

internal class UserLoggedInDomainEventHandler(ILogger<UserLoggedInDomainEventHandler> logger) : IDomainEventHandler<UserLoggedInDomainEvent>
{
    public Task Handle(
        UserLoggedInDomainEvent domainEvent, 
        CancellationToken cancellationToken)
    {
        logger.LogInformation("{UserId} has logged in at {Time}",
            domainEvent.UserId,
            domainEvent.LoggedInAt);
        return Task.CompletedTask;
    }
}
