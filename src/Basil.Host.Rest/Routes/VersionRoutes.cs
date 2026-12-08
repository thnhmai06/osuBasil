using Basil.Application.Rulesets.Messages;
using Basil.Host.Rest.Http;
using Basil.Host.Shared.Info;
using Mediator;

namespace Basil.Host.Rest.Routes;

internal static class VersionRoutes
{
	public static void MapVersion(this RouteGroupBuilder v1)
	{
		v1.MapGet("/version", VersionAsync).WithTags("Version")
			.Returns<VersionBody>().WithSummary("Get Version")
			.WithDescription("Shows the server version and the version of the osu! rulesets it uses.");
	}

	private static async Task<IResult> VersionAsync(ISender sender, CancellationToken ct)
	{
		return Api.Ok(new VersionBody(AppVersion.Current, await sender.Send(new GetRulesetVersion(), ct)));
	}

	/// <summary>The versions the server runs.</summary>
	/// <param name="App">The version of the server.</param>
	/// <param name="Ruleset">The version of the osu! rulesets the server uses.</param>
	internal sealed record VersionBody(string App, string Ruleset);
}