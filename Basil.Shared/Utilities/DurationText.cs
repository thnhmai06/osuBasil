using System.Globalization;

namespace Basil.Shared.Utilities;

/// <summary>Reads the length of time people type: a positive number and a unit, such as <c>30s</c>, <c>30m</c>, <c>12h</c> or <c>7d</c>.</summary>
public static class DurationText
{
	/// <summary>Reads a duration written as a positive number followed by <c>s</c>, <c>m</c>, <c>h</c> or <c>d</c>, in any letter case.</summary>
	/// <param name="text">The text to read.</param>
	/// <param name="duration">The duration, or <see cref="TimeSpan.Zero"/> when the text is not one.</param>
	/// <returns><see langword="true"/> when the text is a duration.</returns>
	public static bool TryParse(string text, out TimeSpan duration)
	{
		duration = TimeSpan.Zero;
		if (text.Length < 2 ||
		    !double.TryParse(text[..^1], NumberStyles.Float, CultureInfo.InvariantCulture, out var amount) ||
		    !(amount > 0))
			return false;

		var unit = char.ToLowerInvariant(text[^1]) switch
		{
			's' => TimeSpan.FromSeconds(1),
			'm' => TimeSpan.FromMinutes(1),
			'h' => TimeSpan.FromHours(1),
			'd' => TimeSpan.FromDays(1),
			_ => TimeSpan.Zero
		};
		if (unit == TimeSpan.Zero) return false;

		duration = unit * amount;
		return true;
	}
}
