using System.Text.Json;

namespace Basil.Host.Rest.Tests;

/// <summary>Positive controls proving the schema validator accepts matching payloads and rejects contract drift.</summary>
public sealed class ResponseSchemaTests
{
	[Theory]
	[InlineData("{\"id\":1,\"privileges\":[\"player\"]}", true)]
	[InlineData("{\"privileges\":[\"player\"]}", false)]
	[InlineData("{\"id\":\"1\",\"privileges\":[\"player\"]}", false)]
	[InlineData("{\"id\":1,\"privileges\":[\"unknown\"]}", false)]
	[InlineData("{\"id\":1,\"privileges\":[\"player\"],\"undocumented\":true}", false)]
	[Trait("Technique", "EP")]
	[Trait("Story", "RH-16")]
	[Trait("Source", "response-envelope.md")]
	public void RH_16_SchemaComparison_DetectsPayloadDrift(string payload, bool matches)
	{
		using var document = JsonDocument.Parse("""
			{
			  "components": { "schemas": { "User": {
			    "type": "object", "required": ["id", "privileges"],
			    "properties": {
			      "id": { "type": "integer" },
			      "privileges": { "type": "array", "items": { "type": "string", "enum": ["player"] } }
			    }
			  } } },
			  "schema": { "$ref": "#/components/schemas/User" }
			}
			""");
		using var actual = JsonDocument.Parse(payload);
		ResponseSchema.Errors(document.RootElement, document.RootElement.GetProperty("schema"), actual.RootElement)
			.Any().Should().Be(!matches);
	}

	[Theory]
	[InlineData("null", true)]
	[InlineData("{\"offset\":0,\"timestamp\":\"2026-12-05T00:00:00Z\"}", true)]
	[InlineData("{\"offset\":\"0\",\"timestamp\":\"2026-12-05T00:00:00Z\"}", false)]
	[InlineData("{\"offset\":0,\"timestamp\":\"invalid\"}", false)]
	[Trait("Technique", "EP")]
	[Trait("Story", "RH-17")]
	[Trait("Source", "response-envelope.md")]
	public void RH_17_SchemaComparison_ChecksNullableMetadata(string payload, bool matches)
	{
		using var schema = JsonDocument.Parse("""
			{ "anyOf": [ { "type": "null" }, {
			  "allOf": [ { "type": "object", "required": ["offset", "timestamp"] } ],
			  "type": "object",
			  "properties": { "offset": { "type": "integer" }, "timestamp": { "type": "string", "format": "date-time" } }
			} ] }
			""");
		using var actual = JsonDocument.Parse(payload);
		ResponseSchema.Errors(schema.RootElement, schema.RootElement, actual.RootElement)
			.Any().Should().Be(!matches);
	}

	[Theory]
	[InlineData("{\"id\":1,\"extra\":\"x\"}", true)]
	[InlineData("{\"id\":1}", true)]
	[InlineData("{\"id\":1,\"extra\":\"x\",\"undocumented\":true}", false)]
	[InlineData("{\"id\":1,\"extra\":2}", false)]
	[Trait("Technique", "EP")]
	[Trait("Story", "RH-19")]
	[Trait("Source", "response-envelope.md")]
	public void RH_19_SchemaComparison_MergesAllOfPropertiesBeforeFlaggingUndeclared(string payload, bool matches)
	{
		using var document = JsonDocument.Parse("""
			{
			  "components": { "schemas": { "Base": {
			    "type": "object", "required": ["id"], "properties": { "id": { "type": "integer" } }
			  } } },
			  "schema": { "allOf": [ { "$ref": "#/components/schemas/Base" },
			    { "type": "object", "properties": { "extra": { "type": "string" } } } ] }
			}
			""");
		using var actual = JsonDocument.Parse(payload);
		ResponseSchema.Errors(document.RootElement, document.RootElement.GetProperty("schema"), actual.RootElement)
			.Any().Should().Be(!matches);
	}

	[Fact]
	[Trait("Technique", "EP")]
	[Trait("Story", "RH-20")]
	[Trait("Source", "response-envelope.md")]
	public void RH_20_SchemaComparison_ReportsUnsupportedReferenceAsError()
	{
		using var schema = JsonDocument.Parse("""{ "$ref": "other.json#/Thing" }""");
		using var actual = JsonDocument.Parse("{}");
		ResponseSchema.Errors(schema.RootElement, schema.RootElement, actual.RootElement)
			.Should().ContainSingle().Which.Should().Contain("unsupported or unresolved schema reference");
	}
}
