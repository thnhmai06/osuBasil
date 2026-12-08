using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace Basil.Host.Rest.Http;

/// <summary>The schemas of the envelope every JSON answer comes in, exactly as <see cref="Envelope{T}"/> is written.</summary>
internal static class EnvelopeSchemas
{
	public const string Success = "SuccessEnvelope";
	public const string Error = "ErrorEnvelope";
	public const string Meta = "PageMeta";

	/// <summary>The paging block of a list answer.</summary>
	public static OpenApiSchema PageMeta()
	{
		return new OpenApiSchema
		{
			Type = JsonSchemaType.Object,
			Description = "Where the page sits in the list.",
			Required = new HashSet<string> { "offset", "limit", "hasNext" },
			Properties = new Dictionary<string, IOpenApiSchema>
			{
				["offset"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Description = "The number of items skipped." },
				["limit"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Description = "The most items on the page." },
				["hasNext"] = new OpenApiSchema { Type = JsonSchemaType.Boolean, Description = "Whether a next page exists." }
			}
		};
	}

	/// <summary>The answer to a request that succeeded; <c>meta</c> holds paging only on a page of a list.</summary>
	/// <param name="document">The document the schema is for.</param>
	/// <param name="status">The status of the answer, or <see langword="null"/> for any success.</param>
	/// <param name="data">The schema of <c>data</c>, or <see langword="null"/> when it varies by route.</param>
	/// <param name="paged">Whether the answer is a page of a list.</param>
	public static OpenApiSchema OfSuccess(OpenApiDocument document, int? status = null, IOpenApiSchema? data = null,
		bool paged = false)
	{
		var properties = new Dictionary<string, IOpenApiSchema>
		{
			["success"] = new OpenApiSchema { Type = JsonSchemaType.Boolean, Enum = [JsonValue.Create(true)], Description = "Always true." },
			["code"] = Code(status, "The HTTP status of the answer."),
			["message"] = new OpenApiSchema { Type = JsonSchemaType.String, Description = "A sentence about the result." },
			["data"] = data ?? new OpenApiSchema { Description = "The result; what it holds depends on the route." }
		};
		properties["meta"] = paged
			? new OpenApiSchemaReference(Meta, document)
			: new OpenApiSchema { Type = JsonSchemaType.Null, Description = "Always null; only a page of a list has paging." };
		properties["errors"] = new OpenApiSchema { Type = JsonSchemaType.Null, Description = "Always null." };
		var required = new HashSet<string> { "success", "code", "message", "data", "meta", "errors", "timestamp" };

		properties["timestamp"] = Timestamp();
		return new OpenApiSchema { Type = JsonSchemaType.Object, Required = required, Properties = properties };
	}

	/// <summary>The answer to a request that was refused, with <c>errors.code</c> narrowed to the codes the status can carry.</summary>
	/// <param name="status">The status of the answer, or <see langword="null"/> for any refusal.</param>
	/// <param name="codes">The codes the status can carry, or <see langword="null"/> for any.</param>
	public static OpenApiSchema OfError(int? status = null, IReadOnlyList<string>? codes = null)
	{
		var code = new OpenApiSchema { Type = JsonSchemaType.String, Description = "The stable code of the refusal; a client acts on it, not on the message." };
		if (codes is not null) code.Enum = [.. codes.Select(value => (JsonNode)JsonValue.Create(value)!)];

		return new OpenApiSchema
		{
			Type = JsonSchemaType.Object,
			Required = new HashSet<string> { "success", "code", "message", "data", "meta", "errors", "timestamp" },
			Properties = new Dictionary<string, IOpenApiSchema>
			{
				["success"] = new OpenApiSchema { Type = JsonSchemaType.Boolean, Enum = [JsonValue.Create(false)], Description = "Always false." },
				["code"] = Code(status, "The HTTP status of the answer."),
				["message"] = new OpenApiSchema { Type = JsonSchemaType.String, Description = "The sentence that tells the refusal." },
				["data"] = new OpenApiSchema { Type = JsonSchemaType.Null, Description = "Always null." },
				["meta"] = new OpenApiSchema { Type = JsonSchemaType.Null, Description = "Always null." },
				["errors"] = new OpenApiSchema
				{
					Type = JsonSchemaType.Object,
					Description = "What was refused.",
					Required = new HashSet<string> { "code" },
					Properties = new Dictionary<string, IOpenApiSchema> { ["code"] = code }
				},
				["timestamp"] = Timestamp()
			}
		};
	}

	private static OpenApiSchema Code(int? status, string description)
	{
		var code = new OpenApiSchema { Type = JsonSchemaType.Integer, Description = description };
		if (status is { } value) code.Enum = [JsonValue.Create(value)];

		return code;
	}

	private static OpenApiSchema Timestamp()
	{
		return new OpenApiSchema
			{ Type = JsonSchemaType.String, Format = "date-time", Description = "When the server made the answer." };
	}
}
