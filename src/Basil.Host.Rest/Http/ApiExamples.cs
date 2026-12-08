using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Basil.Application.Shared.Paging;
using Basil.Host.Rest.Http.Samples;
using Basil.Host.Rest.Sse;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.OpenApi;

namespace Basil.Host.Rest.Http;

/// <summary>Attaches the examples of <see cref="ApiSamples"/> to an operation of the API reference: its parameters, its request body, its success answer and the events of a live route.</summary>
internal static partial class ApiExamples
{
	/// <summary>The time every example answer is stamped with, written as the error examples write it.</summary>
	private static readonly string Stamp = SampleUsers.Now.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

	public static void Apply(OpenApiOperation operation, ApiDescription description, IList<object> metadata)
	{
		var method = description.HttpMethod!;
		var pattern = "/" + Catchall().Replace(description.RelativePath!, "{").TrimEnd('/');
		var route = $"{method} {pattern}";

		foreach (var parameter in (operation.Parameters ?? []).OfType<OpenApiParameter>())
			parameter.Example ??= ApiSamples.Parameter(method, pattern, parameter.Name!);

		if (metadata.OfType<SseRoute>().Any())
		{
			ApplyEvents(operation, route, metadata);
			return;
		}

		if (metadata.OfType<ResponseFile>().Any() || metadata.OfType<ResponseRedirect>().Any()) return;

		ApplyAnswer(operation, route, metadata);
		ApplyBody(operation, route, metadata);
	}

	private static void ApplyAnswer(OpenApiOperation operation, string route, IList<object> metadata)
	{
		var data = metadata.OfType<ResponseData>().FirstOrDefault();
		var status = data?.Status ?? StatusCodes.Status200OK;
		var settings = metadata.OfType<SettingsShape>().FirstOrDefault();

		object? payload = null;
		PageMeta? meta = null;
		if (data is not null && data.Status != StatusCodes.Status202Accepted)
		{
			if (settings is not null)
				payload = settings.All ? ApiSamples.AllSettings() : ApiSamples.SettingsCategory("general");
			else
			{
				payload = ApiSamples.Answer(route, data.Type, data.IsList);
				if (data.IsList) meta = new PageMeta(0, 25, false);
			}
		}

		var message = status switch
		{
			StatusCodes.Status201Created => route == "POST /v1/auth/login" ? "Signed in" : "Created successfully",
			StatusCodes.Status202Accepted => route.StartsWith("POST /v1/scores", StringComparison.Ordinal)
				? "Calculation started"
				: "Reload started",
			_ when route == "POST /v1/diagnostics/{category}/{action}" => "Cache cleared",
			_ when data is null => "Operation successful",
			_ when route.StartsWith("PATCH", StringComparison.Ordinal) => "Updated successfully",
			_ => "Retrieval successful"
		};

		var envelope = JsonSerializer.SerializeToNode(new Envelope<object>(true, status, message, payload, meta, null, SampleUsers.Now),
			Api.Json)!;
		Mediate(envelope);
		if (operation.Responses!.TryGetValue(status.ToString(CultureInfo.InvariantCulture), out var response) &&
		    MediaOf(response.Content, "application/json") is { } media)
			media.Example = envelope;
	}

	private static void ApplyBody(OpenApiOperation operation, string route, IList<object> metadata)
	{
		if (metadata.OfType<RequestBody>().FirstOrDefault() is not { } body ||
		    MediaOf(operation.RequestBody?.Content, "application/json") is not { } media)
			return;

		var sample = metadata.OfType<SettingsShape>().Any() && body.Type == typeof(object)
			? ApiSamples.SettingsChange()
			: JsonSerializer.SerializeToNode(ApiSamples.Body(route, body.Type), Api.Json)!;
		DropNulls(sample);
		Mediate(sample);
		media.Example = sample;
	}

	private static void ApplyEvents(OpenApiOperation operation, string route, IList<object> metadata)
	{
		if (!operation.Responses!.TryGetValue("200", out var response) ||
		    MediaOf(response.Content, "text/event-stream") is not { } media)
			return;

		media.Examples = new Dictionary<string, IOpenApiExample>();
		foreach (var sent in StreamResponse.EventsOf(metadata))
		{
			var data = JsonSerializer.SerializeToNode(ApiSamples.Event(route, sent), Api.Json)!;
			Mediate(data);
			media.Examples[sent.Name] = new OpenApiExample
			{
				Value = new JsonObject { ["event"] = sent.Name, ["data"] = data.ToJsonString(Api.Json) }
			};
		}
	}

	private static OpenApiMediaType? MediaOf(IDictionary<string, IOpenApiMediaType>? content, string type)
	{
		return content is not null && content.TryGetValue(type, out var media) ? media as OpenApiMediaType : null;
	}

	// Writes the instants as the error examples do ("Z" for UTC) and stamps the answers with the fixed time.
	private static JsonNode? Mediate(JsonNode? node)
	{
		switch (node)
		{
			case JsonObject jsonObject:
				foreach (var (key, value) in jsonObject.ToList())
				{
					var written = key == "timestamp" && value is JsonValue ? JsonValue.Create(Stamp) : Mediate(value);
					if (!ReferenceEquals(written, value)) jsonObject[key] = written;
				}

				return node;
			case JsonArray array:
				for (var index = 0; index < array.Count; index++)
				{
					var written = Mediate(array[index]);
					if (!ReferenceEquals(written, array[index])) array[index] = written;
				}

				return node;
			case JsonValue value when value.TryGetValue<string>(out var text) && UtcOffset().IsMatch(text):
				return JsonValue.Create(text[..^6] + "Z");
			default:
				return node;
		}
	}

	// A request that leaves a field out reads the same as one that sends null, so the example leaves it out.
	private static void DropNulls(JsonNode? node)
	{
		switch (node)
		{
			case JsonObject jsonObject:
				foreach (var (key, value) in jsonObject.ToList())
					if (value is null) jsonObject.Remove(key);
					else DropNulls(value);
				break;
			case JsonArray array:
				foreach (var item in array) DropNulls(item);
				break;
		}
	}

	[GeneratedRegex(@"\{\*+")]
	private static partial Regex Catchall();

	[GeneratedRegex(@"^\d{4}-\d\d-\d\dT[\d:.]+\+00:00$")]
	private static partial Regex UtcOffset();
}
