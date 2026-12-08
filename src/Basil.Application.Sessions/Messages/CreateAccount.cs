using Basil.Application.Sessions.Objects;
using Basil.Domain.Users;
using Mediator;

namespace Basil.Application.Sessions.Messages;

public sealed record CreateAccount(Session Actor, UserData Data, string Password, UserPrivileges? Privileges)
	: IRequest<(UserRecord? User, UserActionResult Result)>;