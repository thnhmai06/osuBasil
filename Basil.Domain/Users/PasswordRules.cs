namespace Basil.Domain.Users;

/// <summary>The rules a password must follow.</summary>
public static class PasswordRules
{
	/// <summary>The fewest characters a password has.</summary>
	public const int MinLength = 8;

	/// <summary>The most characters a password has.</summary>
	public const int MaxLength = 128;

	/// <summary>Checks that a password is neither shorter than <see cref="MinLength" /> nor longer than <see cref="MaxLength" />.</summary>
	/// <param name="password">The plain text password.</param>
	/// <returns><see langword="true" /> when the password follows the rules.</returns>
	public static bool IsValid(string password)
	{
		return password.Length is >= MinLength and <= MaxLength;
	}
}
