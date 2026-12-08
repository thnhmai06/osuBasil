using Basil.Application.Chat.Messages;
using Basil.Application.Chat.Objects;
using Basil.Application.Servers.Messages.Channels;
using Basil.Application.Servers.Objects;
using Basil.Domain.Chat;
using Basil.Domain.Users;
using Basil.Gateway.Limits;
using Basil.Host.Rest.Http;
using Basil.Host.Shared.Views;
using Mediator;

namespace Basil.Host.Rest.Routes;

internal static class ChannelRoutes
{
	public static void MapChannels(this RouteGroupBuilder v1)
	{
		var channels = v1.MapGroup("/channels").WithTags("Channels");
		channels.MapGet("/", List).Admitted(WorkClass.Listing)
			.Returns<IReadOnlyList<ChannelView>>().WithSummary("List Channels")
			.WithDescription("""
			                 Browses the general channels the caller can read.

			                 **Business Rules**

			                 - Hidden channels are listed only to users with the Moderator privilege.
			                 """);
		channels.MapPost("/", CreateAsync).Takes<CreateChannelRequest>().Returns<ChannelView>(201)
			.Refuses(ServerActionResult.Denied, ServerActionResult.NameTaken).Fails(RestErrors.NameRequired)
			.Throws<InvalidChannelNameException>().Throws<InvalidChannelTopicException>()
			.Throws<InvalidChannelPrivilegesException>().WithSummary("Create Channel")
			.WithDescription("""
			                 Creates a general channel.

			                 **Preconditions**

			                 - The caller has the Moderator privilege.

			                 **Business Rules**

			                 - A field left out takes its default: no topic, readable and writable by everyone, not joined automatically, listed.
			                 """);
		channels.MapPatch("/{name}", PatchAsync).Takes<PatchChannelRequest>().Returns<ChannelView>()
			.Refuses(ServerActionResult.Denied, ChannelJoinResult.NotFound, ChannelJoinResult.Closed)
			.Throws<InvalidChannelTopicException>().Throws<InvalidChannelPrivilegesException>()
			.WithSummary("Update Channel")
			.WithDescription("""
			                 Changes the settings of a general channel.

			                 **Preconditions**

			                 - The caller has the Moderator privilege.

			                 **Business Rules**

			                 - Only the fields sent change.

			                 **Side Effects**

			                 - Members who can no longer read the channel are removed from it.
			                 """);
		channels.MapDelete("/{name}", DeleteAsync).Refuses(ChannelJoinResult.Denied, ChannelJoinResult.NotFound)
			.WithSummary("Delete Channel")
			.WithDescription("""
			                 Removes a general channel.

			                 **Preconditions**

			                 - The caller has the Moderator privilege.
			                 """);
	}

	private static async Task<IResult> List(HttpContext context, ISender sender)
	{
		return Api.Ok((await sender.Send(new ListChannels(context.Session()), context.RequestAborted))
			.Select(ChannelView.Of).ToList());
	}

	private static async Task<IResult> CreateAsync(HttpContext context, ISender sender)
	{
		if (await sender.Send(new MayManageChannels(context.Session()), context.RequestAborted) is
		    var may and not ServerActionResult.Ok)
			return may.Refusal();

		var (request, refused) = await context.ReadBodyAsync<CreateChannelRequest>();
		if (refused is not null) return refused;

		if (string.IsNullOrWhiteSpace(request!.Name)) return Api.Error(RestErrors.NameRequired);

		var record = new GeneralChannelRecord
		{
			Name = request.Name,
			Value = GeneralChannelData.Of(request.Topic, request.ReadPrivileges, request.WritePrivileges,
				request.AutoJoin, request.Visible)
		};

		var result = await sender.Send(new CreateGeneralChannel(context.Session(), record), context.RequestAborted);
		return result == ServerActionResult.Ok ? Api.Created(ChannelView.Of(record)) : result.Refusal();
	}

	/// <param name="name">The name of the channel, with its leading <c>#</c> written as <c>%23</c>.</param>
	internal static async Task<IResult> PatchAsync(HttpContext context, string name, ISender sender)
	{
		if (await sender.Send(new MayManageChannels(context.Session()), context.RequestAborted) is
		    var may and not ServerActionResult.Ok)
			return may.Refusal();

		var (request, refused) = await context.ReadBodyAsync<PatchChannelRequest>();
		if (refused is not null) return refused;

		var change = new GeneralChannelChange(request!.Topic,
			request.ReadPrivileges, request.WritePrivileges, request.AutoJoin,
			request.Visible);

		var (result, channel) = await sender.Send(new ConfigureGeneralChannel(context.Session(), name, change),
			context.RequestAborted);
		return result == ChannelJoinResult.Ok
			? Api.Ok(ChannelView.Of(channel!.Record), "Updated successfully")
			: result.Refusal();
	}

	/// <param name="name">The name of the channel, with its leading <c>#</c> written as <c>%23</c>.</param>
	internal static async Task<IResult> DeleteAsync(HttpContext context, string name, ISender sender)
	{
		var (result, _) = await sender.Send(new DeleteGeneralChannel(context.Session(), name),
			context.RequestAborted);
		return result.Answer();
	}

	/// <summary>What to create a general channel with.</summary>
	/// <param name="Name">The name of the channel: at least two characters, starting with <c>#</c>, with no whitespace or comma.</param>
	/// <param name="Topic">The topic of the channel; empty when left out.</param>
	/// <param name="ReadPrivileges">The privileges a user needs to read the channel; none when left out, so everyone can read.</param>
	/// <param name="WritePrivileges">The privileges a user needs to write to the channel; none when left out, so everyone can write.</param>
	/// <param name="AutoJoin">Whether users join the channel automatically when they sign in; no when left out.</param>
	/// <param name="Visible">Whether the channel is listed; yes when left out.</param>
	public sealed record CreateChannelRequest(
		string? Name,
		string? Topic,
		UserPrivileges? ReadPrivileges,
		UserPrivileges? WritePrivileges,
		bool? AutoJoin,
		bool? Visible);

	/// <summary>The settings of a general channel to change; a field left out stays as it is.</summary>
	/// <param name="Topic">The new topic.</param>
	/// <param name="ReadPrivileges">The new privileges a user needs to read the channel.</param>
	/// <param name="WritePrivileges">The new privileges a user needs to write to the channel.</param>
	/// <param name="AutoJoin">Whether users join the channel automatically when they sign in.</param>
	/// <param name="Visible">Whether the channel is listed.</param>
	public sealed record PatchChannelRequest(
		string? Topic,
		UserPrivileges? ReadPrivileges,
		UserPrivileges? WritePrivileges,
		bool? AutoJoin,
		bool? Visible);
}