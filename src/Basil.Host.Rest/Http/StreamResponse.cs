using System.Text;
using Basil.Host.Rest.Sse;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Basil.Host.Rest.Http;

/// <summary>Describes the answer of a live route: the events it sends, each with the schema of its data.</summary>
internal static class StreamResponse
{
	/// <summary>The events a live route sends: the ones it declares, then the notice every stream ends with when the server shuts down.</summary>
	public static StreamEvent[] EventsOf(IEnumerable<object> metadata)
	{
		return
		[
			.. metadata.OfType<RouteEvents>().SelectMany(declared => declared.Events),
			new StreamEvent("server", typeof(ServerNotice),
				"Sent last when the server shuts down; the stream ends after it.")
		];
	}

	public static async Task<OpenApiResponse> DescribeAsync(OpenApiOperationTransformerContext context,
		IEnumerable<object> metadata, CancellationToken ct)
	{
		var events = EventsOf(metadata);

		var schemas = new List<IOpenApiSchema>();
		var description = new StringBuilder(
			"A stream of Server-Sent Events. A line that starts with a colon is a keep-alive and carries no data. `data` of each event is JSON.\n");
		foreach (var sent in events)
		{
			var data = await context.GetOrCreateSchemaAsync(sent.Data, null, ct);
			schemas.Add(new OpenApiSchema
			{
				Type = JsonSchemaType.Object,
				Required = new HashSet<string> { "event", "data" },
				Properties = new Dictionary<string, IOpenApiSchema>
				{
					["event"] = new OpenApiSchema
						{ Type = JsonSchemaType.String, Const = sent.Name, Description = "The name of the event." },
					["data"] = new OpenApiSchema
					{
						Type = JsonSchemaType.String,
						Description = "What the event carries, as JSON.",
						ContentMediaType = "application/json",
						ContentSchema = sent.IsList ? new OpenApiSchema { Type = JsonSchemaType.Array, Items = data } : data
					}
				}
			});
			description.Append($"\n- `{sent.Name}` — {sent.Description}");
		}

		return new OpenApiResponse
		{
			Description = description.ToString(),
			Content = new Dictionary<string, IOpenApiMediaType>
			{
				["text/event-stream"] = new OpenApiMediaType
					{ ItemSchema = schemas.Count == 1 ? schemas[0] : new OpenApiSchema { OneOf = schemas } }
			}
		};
	}
}
