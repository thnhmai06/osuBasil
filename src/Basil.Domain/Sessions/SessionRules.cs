namespace Basil.Domain.Sessions;

/// <summary>The time limits and type rules that decide how a session ages.</summary>
public static class SessionRules
{
	/// <summary>How long a session may stay silent before a new sign-in of the same type may take its place.</summary>
	public static TimeSpan ReplaceableAfter => TimeSpan.FromSeconds(10);

	extension(SessionType type)
	{
		/// <summary>How long a session of this type may stay silent before it expires: 8 hours for an API session, 300 seconds for every other type.</summary>
		public TimeSpan ExpiresAfter => type switch
		{
			SessionType.Api => TimeSpan.FromHours(8),
			_ => TimeSpan.FromSeconds(300)
		};

		/// <summary>Whether a user may hold only one live session of this type; every type but <see cref="SessionType.StableTourney" /> and <see cref="SessionType.Api" /> is.</summary>
		public bool IsExclusive => type is not (SessionType.StableTourney or SessionType.Api);
	}
}