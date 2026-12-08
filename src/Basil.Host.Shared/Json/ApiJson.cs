using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Basil.Host.Shared.Json;

public static class ApiJson
{
	public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
	{
		// The API is JSON over HTTPS read by programs: "+" and non-ASCII letters are not escaped to \uXXXX.
		Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
		// A number is a number: the API neither reads nor writes one as a string.
		NumberHandling = JsonNumberHandling.Strict,
		Converters = { new FlagsArrayConverterFactory(), new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
	};
}