using System.Text;

namespace Basil.Infrastructure.Bot.Handlers.Commands;

/// <summary>Splits one command into its words.</summary>
internal static class CommandLine
{
	public static IReadOnlyList<string> Tokenize(string segment)
	{
		var tokens = new List<string>();
		var current = new StringBuilder();
		var inQuote = false;

		for (var i = 0; i < segment.Length; i++)
		{
			var c = segment[i];

			if (IsEscape(segment, i))
			{
				current.Append(segment[++i]);
			}
			else if (c == '"')
			{
				inQuote = !inQuote;
			}
			else if (c == ' ' && !inQuote)
			{
				if (current.Length == 0) continue;
				tokens.Add(current.ToString());
				current.Clear();
			}
			else
			{
				current.Append(c);
			}
		}

		if (current.Length > 0)
			tokens.Add(current.ToString());

		return tokens;
	}

	private static bool IsEscape(string text, int index)
	{
		return text[index] == '\\' && index + 1 < text.Length && text[index + 1] is '"' or '\\';
	}
}