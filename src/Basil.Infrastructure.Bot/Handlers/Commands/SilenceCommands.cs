using Basil.Application.Bot.Commands;
using Basil.Application.Bot.Replies;
using Basil.Application.Users.Messages;
using Basil.Application.Users.Persistence;
using Basil.Domain.Users;
using Basil.Shared.Utilities;
using Mediator;

namespace Basil.Infrastructure.Bot.Handlers.Commands;

internal sealed class SilenceCommands(IUserRepository users, ISender sender, TimeProvider clock)
{
	public async Task<bool> SilenceAsync(CommandContext context, IReadOnlyList<string> args, CancellationToken ct)
	{
		if (args.Count < 3 || !DurationText.TryParse(args[1], out var duration))
		{
			await context.Reply(BotReply.BotSilenceUsage, ct);
			return false;
		}

		// The account is looked up only once the typist is known to be allowed to silence.
		if (await Refused(context, ct)) return false;

		if (await users.ResolveAsync(args[0], ct) is not { } target)
		{
			await context.Reply(BotReply.MpUserNotFound, ct);
			return false;
		}

		var outcome = await sender.Send(
			new SilenceUser(context.Actor, target.Id, clock.GetUtcNow() + duration, string.Join(' ', args.Skip(2))), ct);
		if (outcome != UserActionResult.Ok)
		{
			await Describe(context, outcome, ct);
			return false;
		}

		await context.Reply(BotReply.BotSilenced, new { user = target.Value.Name, duration = args[1] }, ct);
		return true;
	}

	public async Task<bool> UnsilenceAsync(CommandContext context, IReadOnlyList<string> args, CancellationToken ct)
	{
		if (args.Count < 1)
		{
			await context.Reply(BotReply.BotUnsilenceUsage, ct);
			return false;
		}

		if (await Refused(context, ct)) return false;

		if (await users.ResolveAsync(string.Join(' ', args), ct) is not { } target)
		{
			await context.Reply(BotReply.MpUserNotFound, ct);
			return false;
		}

		var outcome = await sender.Send(new UnsilenceUser(context.Actor, target.Id, null), ct);
		if (outcome != UserActionResult.Ok)
		{
			await Describe(context, outcome, ct);
			return false;
		}

		await context.Reply(BotReply.BotUnsilenced, new { user = target.Value.Name }, ct);
		return true;
	}

	// Asks the Users module whether the typist may silence at all; the answer does not depend on who is aimed at.
	private async Task<bool> Refused(CommandContext context, CancellationToken ct)
	{
		if (await sender.Send(new MaySilenceUser(context.Actor, context.Sender.Id), ct) == UserActionResult.Ok)
			return false;

		await context.Reply(BotReply.BotSilenceDenied, ct);
		return true;
	}

	private static Task Describe(CommandContext context, UserActionResult outcome, CancellationToken ct)
	{
		return outcome switch
		{
			UserActionResult.Denied => context.Reply(BotReply.BotSilenceDenied, ct),
			UserActionResult.NotOutranking => context.Reply(BotReply.BotSilenceNotUnder, ct),
			UserActionResult.SystemAccount => context.Reply(BotReply.BotSilenceSystemAccount, ct),
			UserActionResult.Self => context.Reply(BotReply.BotSilenceSelf, ct),
			UserActionResult.NotFound or UserActionResult.Deleted => context.Reply(BotReply.MpUserNotFound, ct),
			_ => context.Reply(BotReply.BotSilenceRefused, new { outcome = outcome.ToString() }, ct)
		};
	}
}
