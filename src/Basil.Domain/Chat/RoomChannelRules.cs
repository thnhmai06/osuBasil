namespace Basil.Domain.Chat;

/// <summary>The naming rules of the chat channel that belongs to a multiplayer room.</summary>
public static class RoomChannelRules
{
	/// <summary>The text every room channel name starts with.</summary>
	public const string Prefix = "#mp_";

	/// <summary>The text every normal room channel name starts with; the channel is internal, seen only by the people in the room.</summary>
	public const string NormalPrefix = "#mp_r";

	/// <summary>Gets the name of the channel of a tournament room.</summary>
	/// <param name="roomId">The id of the room's match.</param>
	/// <returns>The channel name.</returns>
	public static string NameFor(int roomId)
	{
		return $"{Prefix}{roomId}";
	}

	/// <summary>Gets the internal name of the channel of a normal room, which has no match id.</summary>
	/// <param name="wireId">The number of the room on the osu! wire.</param>
	/// <returns>The channel name.</returns>
	public static string NameForNormal(int wireId)
	{
		return $"{NormalPrefix}{wireId}";
	}

	/// <summary>Reads the wire id out of a normal room channel name.</summary>
	/// <param name="name">The channel name.</param>
	/// <param name="wireId">The wire id of the room, or 0 when the name is not a normal room channel name.</param>
	/// <returns><see langword="true" /> when the name is the normal prefix followed by digits only that fit a wire id.</returns>
	public static bool TryParseNormal(string name, out int wireId)
	{
		wireId = 0;
		if (!name.StartsWith(NormalPrefix, StringComparison.Ordinal)) return false;

		var digits = name.AsSpan(NormalPrefix.Length);
		return !digits.IsEmpty && digits.IndexOfAnyExceptInRange('0', '9') < 0 && int.TryParse(digits, out wireId);
	}

	/// <summary>Reads the room identifier out of a room channel name.</summary>
	/// <param name="name">The channel name.</param>
	/// <param name="roomId">The id of the room's match, or 0 when the name is not a tournament room channel name.</param>
	/// <returns><see langword="true" /> when the name is the prefix followed by digits only that fit a room identifier.</returns>
	public static bool TryParse(string name, out int roomId)
	{
		roomId = 0;
		if (!name.StartsWith(Prefix, StringComparison.Ordinal)) return false;

		var digits = name.AsSpan(Prefix.Length);
		return !digits.IsEmpty && digits.IndexOfAnyExceptInRange('0', '9') < 0 && int.TryParse(digits, out roomId);
	}
}