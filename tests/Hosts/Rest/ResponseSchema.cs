using System.Text.Json;

namespace Basil.Host.Rest.Tests;

// Structural subset used by the REST schemas: references, composition, types, required fields, unexpected fields, enums and formats.
// This is deliberately not a general JSON Schema validator.
internal static class ResponseSchema
{
	internal static IEnumerable<string> Errors(JsonElement document, JsonElement schema, JsonElement value,
		string path = "$")
	{
		if (schema.TryGetProperty("$ref", out var reference))
		{
			var target = document;
			var pointer = reference.GetString()!;
			if (!pointer.StartsWith("#/", StringComparison.Ordinal))
				throw new NotSupportedException($"External schema reference: {pointer}");
			foreach (var segment in pointer[2..].Split('/'))
				target = target.GetProperty(segment.Replace("~1", "/").Replace("~0", "~"));
			foreach (var error in Errors(document, target, value, path)) yield return error;
		}

		if (schema.TryGetProperty("allOf", out var all))
			foreach (var part in all.EnumerateArray())
				foreach (var error in Errors(document, part, value, path)) yield return error;
		foreach (var keyword in new[] { "anyOf", "oneOf" })
		{
			if (!schema.TryGetProperty(keyword, out var choices)) continue;
			var matches = choices.EnumerateArray().Count(part => !Errors(document, part, value, path).Any());
			if (matches == 0 || keyword == "oneOf" && matches != 1)
				yield return $"{path}: does not satisfy {keyword}";
		}

		if (schema.TryGetProperty("type", out var type))
		{
			IEnumerable<string?> types = type.ValueKind == JsonValueKind.Array
				? type.EnumerateArray().Select(item => item.GetString())
				: [type.GetString()];
			if (!types.Any(name => MatchesType(name, value)))
			{
				yield return $"{path}: expected {type}, got {value.ValueKind}";
				yield break;
			}
		}

		if (schema.TryGetProperty("enum", out var allowed) &&
		    !allowed.EnumerateArray().Any(item => JsonElement.DeepEquals(item, value)))
			yield return $"{path}: {value} is outside the documented enum";

		if (value.ValueKind == JsonValueKind.Object)
		{
			if (schema.TryGetProperty("required", out var required))
				foreach (var field in required.EnumerateArray())
					if (!value.TryGetProperty(field.GetString()!, out _))
						yield return $"{path}.{field.GetString()}: required property is missing";

			var allowsAdditional = schema.TryGetProperty("additionalProperties", out var additional) &&
			                       additional.ValueKind != JsonValueKind.False;

			if (schema.TryGetProperty("properties", out var properties))
			{
				foreach (var property in properties.EnumerateObject())
					if (value.TryGetProperty(property.Name, out var actual))
						foreach (var error in Errors(document, property.Value, actual, $"{path}.{property.Name}"))
							yield return error;

				if (!allowsAdditional)
					foreach (var actual in value.EnumerateObject())
						if (!properties.TryGetProperty(actual.Name, out _))
							yield return $"{path}.{actual.Name}: unexpected property not declared in schema";
			}
			else if (allowsAdditional && additional.ValueKind == JsonValueKind.Object)
			{
				foreach (var actual in value.EnumerateObject())
					foreach (var error in Errors(document, additional, actual.Value, $"{path}.{actual.Name}"))
						yield return error;
			}
		}

		if (value.ValueKind == JsonValueKind.Array && schema.TryGetProperty("items", out var items))
		{
			var index = 0;
			foreach (var item in value.EnumerateArray())
			{
				foreach (var error in Errors(document, items, item, $"{path}[{index}]")) yield return error;
				index++;
			}
		}

		if (value.ValueKind == JsonValueKind.String && schema.TryGetProperty("format", out var format))
		{
			if (format.GetString() == "date-time" && !value.TryGetDateTimeOffset(out _))
				yield return $"{path}: expected a date-time";
			if (format.GetString() == "uuid" && !Guid.TryParse(value.GetString(), out _))
				yield return $"{path}: expected a UUID";
		}
	}

	private static bool MatchesType(string? type, JsonElement value)
	{
		return type switch
		{
			"null" => value.ValueKind == JsonValueKind.Null,
			"object" => value.ValueKind == JsonValueKind.Object,
			"array" => value.ValueKind == JsonValueKind.Array,
			"string" => value.ValueKind == JsonValueKind.String,
			"boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
			"number" => value.ValueKind == JsonValueKind.Number,
			"integer" => value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number) &&
			             decimal.Truncate(number) == number,
			_ => throw new NotSupportedException($"Schema type: {type}")
		};
	}
}
