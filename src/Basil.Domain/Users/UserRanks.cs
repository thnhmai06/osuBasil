using Basil.Domain.Game;
using Basil.Shared.Utilities;

namespace Basil.Domain.Users;

/// <summary>The rank an account holds in each game mode, set by hand; 0 means the game shows no rank, and two accounts may hold the same rank.</summary>
public readonly record struct UserRanks
{
	/// <summary>The rank in osu!standard.</summary>
	/// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
	public int Standard { get; init => field = Check(value); }

	/// <summary>The rank in osu!taiko.</summary>
	/// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
	public int Taiko { get; init => field = Check(value); }

	/// <summary>The rank in osu!catch.</summary>
	/// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
	public int Catch { get; init => field = Check(value); }

	/// <summary>The rank in osu!mania.</summary>
	/// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
	public int Mania { get; init => field = Check(value); }

	/// <summary>The rank in a game mode.</summary>
	/// <exception cref="ArgumentOutOfRangeException">The value is not a defined game mode.</exception>
	public int this[GameMode mode] => mode.ThrowIfInvalid() switch
	{
		GameMode.Standard => Standard,
		GameMode.Taiko => Taiko,
		GameMode.Catch => Catch,
		_ => Mania
	};

	/// <summary>Tells whether a number is a rank: it is not negative.</summary>
	public static bool IsValid(int rank)
	{
		return rank >= 0;
	}

	/// <summary>Gives the same ranks with the rank of one game mode replaced.</summary>
	/// <exception cref="ArgumentOutOfRangeException">The mode is not a defined game mode, or the rank is negative.</exception>
	public UserRanks With(GameMode mode, int rank)
	{
		return mode.ThrowIfInvalid() switch
		{
			GameMode.Standard => this with { Standard = rank },
			GameMode.Taiko => this with { Taiko = rank },
			GameMode.Catch => this with { Catch = rank },
			_ => this with { Mania = rank }
		};
	}

	private static int Check(int value)
	{
		return IsValid(value)
			? value
			: throw new ArgumentOutOfRangeException(nameof(value), value, "The value must not be negative.");
	}
}
