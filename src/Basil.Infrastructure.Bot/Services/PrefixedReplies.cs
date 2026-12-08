using Basil.Application.Bot.Replies;
using Basil.Application.Shared.Replies;
using Basil.Application.Shared.Settings;

namespace Basil.Infrastructure.Bot.Services;

/// <summary>Words BasilBot's replies with the command prefix the operator set, which every reply may use as <c>{prefix}</c>.</summary>
internal sealed class PrefixedReplies(IReplies<BotReply> replies, ISettingsRepository settings) : IReplies<BotReply>
{
	/// <summary>The argument every BasilBot reply may use for the command prefix.</summary>
	public const string Argument = "prefix";

	public string Text(BotReply reply, object? arguments = null)
	{
		var values = arguments switch
		{
			null => new Dictionary<string, object?>(StringComparer.Ordinal),
			IReadOnlyDictionary<string, object?> given => new Dictionary<string, object?>(given, StringComparer.Ordinal),
			_ => arguments.GetType().GetProperties().ToDictionary(property => property.Name,
				property => property.GetValue(arguments), StringComparer.Ordinal)
		};
		values[Argument] = settings.Current.Bot.CommandPrefix;
		return replies.Text(reply, (IReadOnlyDictionary<string, object?>)values);
	}
}
