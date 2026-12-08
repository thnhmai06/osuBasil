namespace Basil.Application.Sessions.Persistence;

public enum RegistrationFailure : byte
{
	NameTaken,

	Locked,

	PasswordTooShort
}