using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.OpenApi;

namespace Basil.Host.Rest.Http;

/// <summary>Describes the refusals of a route as its error responses: one response for each status, listing every code with its text, with an example for each code.</summary>
internal static class OpenApiErrors
{
	// A fixed time keeps the generated document the same on every request.
	private const string ExampleTime = "2026-01-01T00:00:00Z";

	private const string RetryAfter = "Retry-After";

	/// <summary>Collects every refusal a route can answer with, from what the route declares and what its shape implies.</summary>
	/// <param name="metadata">The metadata of the route.</param>
	/// <param name="paged">Whether the route reads <c>offset</c> and <c>limit</c>.</param>
	public static IEnumerable<ApiError> Of(IEnumerable<object> metadata, bool paged)
	{
		var all = metadata.ToList();
		if (all.OfType<TokenRequired>().Any()) yield return RestErrors.Unauthorized;
		if (paged) yield return RestErrors.PagingOutOfRange;
		if (all.OfType<RequestBody>().FirstOrDefault() is { } body)
			foreach (var error in body.Required
				         ? new[]
				         {
					         RestErrors.Malformed, RestErrors.BodyRequired, RestErrors.BodyNotJson,
					         RestErrors.BodyNotObject, RestErrors.BodyFieldRejected
				         }
				         : [RestErrors.BodyNotJson])
				yield return error;

		foreach (var outcome in all.OfType<RouteRefusals>().SelectMany(refusals => refusals.Outcomes))
		{
			if (OutcomeErrors.IsOk(outcome)) continue;

			var info = OutcomeErrors.Describe(outcome);
			yield return new ApiError(OutcomeResults.StatusOf(info.Kind), info.Code, OutcomeTexts.Of(outcome, info));
		}

		foreach (var error in all.OfType<RouteFailures>().SelectMany(failures => failures.Errors)) yield return error;

		foreach (var thrown in all.OfType<RouteThrows>())
		{
			var info = BusinessErrors.Describe(thrown.Exception);
			yield return new ApiError(OutcomeResults.StatusOf(info.Kind), info.Code, OutcomeTexts.Of(info.Code));
		}

		yield return RestErrors.RateLimited;
		yield return RestErrors.Busy;
		yield return RestErrors.ShuttingDown;
		yield return RestErrors.Internal;
	}

	/// <summary>Builds the error responses of a route, keyed by status.</summary>
	public static IEnumerable<KeyValuePair<string, IOpenApiResponse>> Responses(IEnumerable<ApiError> errors)
	{
		return errors.Distinct().GroupBy(error => error.Status).OrderBy(group => group.Key).Select(group =>
			KeyValuePair.Create(group.Key.ToString(CultureInfo.InvariantCulture), (IOpenApiResponse)Response(group.Key, [.. group])));
	}

	private static OpenApiResponse Response(int status, IReadOnlyList<ApiError> errors)
	{
		var response = new OpenApiResponse
		{
			Description = string.Join('\n', errors.Select(error => $"- `{error.Code}` — {error.Text}")),
			Content = new Dictionary<string, IOpenApiMediaType>
			{
				["application/json"] = new OpenApiMediaType
				{
					Schema = EnvelopeSchemas.OfError(status, [.. errors.Select(error => error.Code).Distinct()]),
					Examples = Examples(status, errors)
				}
			}
		};
		if (status is StatusCodes.Status429TooManyRequests or StatusCodes.Status503ServiceUnavailable)
			response.Headers = new Dictionary<string, IOpenApiHeader>
			{
				[RetryAfter] = new OpenApiHeader
				{
					Description = "The seconds to wait before trying again.",
					Schema = new OpenApiSchema { Type = JsonSchemaType.Integer }
				}
			};

		return response;
	}

	// One example for each code; a code with several texts gets one for each text, numbered after the first.
	private static Dictionary<string, IOpenApiExample> Examples(int status, IReadOnlyList<ApiError> errors)
	{
		var examples = new Dictionary<string, IOpenApiExample>();
		foreach (var error in errors)
		{
			var key = error.Code;
			for (var number = 2; examples.ContainsKey(key); number++) key = error.Code + number.ToString(CultureInfo.InvariantCulture);

			examples[key] = new OpenApiExample { Summary = error.Text, Value = Envelope(status, error) };
		}

		return examples;
	}

	private static JsonObject Envelope(int status, ApiError error)
	{
		return new JsonObject
		{
			["success"] = false,
			["code"] = status,
			["message"] = error.Text,
			["data"] = null,
			["meta"] = null,
			["errors"] = new JsonObject { ["code"] = error.Code },
			["timestamp"] = ExampleTime
		};
	}
}
