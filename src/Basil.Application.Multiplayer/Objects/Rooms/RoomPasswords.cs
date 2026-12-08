using System.Security.Cryptography;

namespace Basil.Application.Multiplayer.Objects.Rooms;

/// <summary>Makes the random passwords of tournament rooms.</summary>
internal static class RoomPasswords
{
	private const string Alphabet = "abcdefghijklmnopqrstuvwxyz0123456789";

	private const int Length = 8;

	/// <summary>Makes a new password of eight lowercase letters and digits.</summary>
	internal static string Generate()
	{
		return RandomNumberGenerator.GetString(Alphabet, Length);
	}
}
