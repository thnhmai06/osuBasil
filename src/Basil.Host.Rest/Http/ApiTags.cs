using Microsoft.OpenApi;

namespace Basil.Host.Rest.Http;

/// <summary>The tags of the API reference: what each one covers, and the group it sits under in the sidebar.</summary>
internal static class ApiTags
{
	private sealed record Tag(string Name, string Description, string? Group = null);

	private const string Accounts = "Accounts";
	private const string Multiplayer = "Multiplayer";
	private const string Chat = "Chat";
	private const string Library = "Beatmaps and scores";
	private const string Server = "Server";

	// A group comes before its tags; the order here is the order of the sidebar.
	private static readonly Tag[] All =
	[
		new(Accounts, "Sign-in and the accounts of the server."),
		new("Auth", "Create and end sessions. A session's token is the one way to call the other routes.", Accounts),
		new("Users", "Accounts: search, create, change and delete them, and read their sessions.", Accounts),
		new(Multiplayer, "Rooms, the matches played in them and their reports."),
		new("Rooms", "Tournament rooms: list and open them, stream one live and give the commands that run its match.",
			Multiplayer),
		new("Matches", "Matches played in rooms: list them and stream a match report.", Multiplayer),
		new(Chat, "Chat channels."),
		new("Channels", "General channels: list, create, change and delete them.", Chat),
		new(Library, "Beatmaps and what players scored on them."),
		new("Beatmapsets", "Search, upload, change and delete beatmapsets.", Library),
		new("Beatmaps", "Read a beatmap and download its audio, video and background.", Library),
		new("Scores", "List scores, read one, download its replay and update the pp of stored scores.", Library),
		new(Server, "Settings and content of the server, and what it reports about itself."),
		new("Settings", "Read and change the settings of the server, by category.", Server),
		new("Announcements", "Send an announcement to the players who are online.", Server),
		new("Menu", "Main-menu banners and seasonal backgrounds.", Server),
		new("Faqs", "Help entries.", Server),
		new("Screenshots", "Screenshots players uploaded.", Server),
		new("Diagnostics", "Live diagnostics of the server and its maintenance runs.", Server),
		new("Version", "The versions of the application and its rulesets.", Server)
	];

	/// <summary>Gives the document the tags that its operations use, with their descriptions and groups.</summary>
	public static void Apply(OpenApiDocument document)
	{
		var used = (document.Paths ?? [])
			.SelectMany(path => (IEnumerable<OpenApiOperation>?)path.Value.Operations?.Values ?? [])
			.SelectMany(operation => (IEnumerable<OpenApiTagReference>?)operation.Tags ?? [])
			.Select(tag => tag.Name)
			.ToHashSet();
		var known = All.Where(tag => used.Contains(tag.Name)).ToList();
		var tags = new List<OpenApiTag>();
		foreach (var group in All.Where(tag => tag.Group is null && known.Any(child => child.Group == tag.Name)))
		{
			tags.Add(new OpenApiTag { Name = group.Name, Description = group.Description, Kind = "nav" });
			tags.AddRange(known.Where(child => child.Group == group.Name).Select(child => new OpenApiTag
			{
				Name = child.Name, Description = child.Description,
				Parent = new OpenApiTagReference(group.Name, document)
			}));
		}

		// A tag an operation names that this table does not know is kept as it is.
		tags.AddRange(used.Where(name => All.All(tag => tag.Name != name)).Select(name => new OpenApiTag { Name = name }));
		document.Tags = new HashSet<OpenApiTag>(tags);
	}
}
