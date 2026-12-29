using SharedKernel;
using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Users;

public sealed record UserLoggedInDomainEvent(
    Guid UserId, 
    DateTime LoggedInAt) : IDomainEvent;