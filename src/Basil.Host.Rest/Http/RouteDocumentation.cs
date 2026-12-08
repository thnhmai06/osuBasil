using Basil.Domain;

namespace Basil.Host.Rest.Http;

/// <summary>Declares what a route answers, reads and refuses with, so the API reference describes it; the declarations are route metadata and change nothing at runtime.</summary>
public static class ResponseExtensions
{
	/// <summary>Declares the type of <c>data</c> in the success answer.</summary>
	/// <param name="builder">The route.</param>
	/// <param name="status">The status of the success answer.</param>
	/// <param name="description">What <c>data</c> holds, for a type that does not say it itself.</param>
	/// <param name="nullable">Whether <c>data</c> can also be null, as when only some calls of the route return it.</param>
	public static RouteHandlerBuilder Returns<TData>(this RouteHandlerBuilder builder, int status = 200,
		string? description = null, bool nullable = false)
	{
		return builder.WithMetadata(new ResponseData(typeof(TData), false, status, description, nullable));
	}

	/// <summary>Declares that <c>data</c> in the success answer is a page of a list of the type.</summary>
	public static RouteHandlerBuilder ReturnsList<TData>(this RouteHandlerBuilder builder)
	{
		return builder.WithMetadata(new ResponseData(typeof(TData), true, 200));
	}

	/// <summary>Declares the JSON body the route reads.</summary>
	public static RouteHandlerBuilder Takes<TBody>(this RouteHandlerBuilder builder)
	{
		return builder.WithMetadata(new RequestBody(typeof(TBody)));
	}

	/// <summary>Declares the JSON body the route reads when one is sent; the route also works without it.</summary>
	public static RouteHandlerBuilder TakesOptional<TBody>(this RouteHandlerBuilder builder)
	{
		return builder.WithMetadata(new RequestBody(typeof(TBody), false));
	}

	/// <summary>Declares that the success answer is a file of one of the media types, not a JSON envelope.</summary>
	/// <param name="builder">The route.</param>
	/// <param name="description">What the file is.</param>
	/// <param name="contentTypes">The media types the file can have.</param>
	public static RouteHandlerBuilder ReturnsFile(this RouteHandlerBuilder builder, string description,
		params string[] contentTypes)
	{
		return builder.WithMetadata(new ResponseFile(description, contentTypes));
	}

	/// <summary>Declares that the success answer is a 307 redirect whose <c>Location</c> names where to repeat the request.</summary>
	public static RouteHandlerBuilder Redirects(this RouteHandlerBuilder builder, string description)
	{
		return builder.WithMetadata(new ResponseRedirect(description));
	}

	/// <summary>Declares that <c>data</c> (and the body, when the route reads one) holds server settings: every category, or one category named in the path.</summary>
	public static RouteHandlerBuilder ReturnsSettings(this RouteHandlerBuilder builder, bool all)
	{
		return builder.WithMetadata(new SettingsShape(all));
	}

	/// <summary>Declares an answer with no body besides the success answer, such as a <c>204</c>.</summary>
	/// <param name="builder">The route.</param>
	/// <param name="status">The status of the answer.</param>
	/// <param name="description">When the route gives it.</param>
	public static RouteHandlerBuilder AnswersEmpty(this RouteHandlerBuilder builder, int status, string description)
	{
		return builder.WithMetadata(new ResponseEmpty(status, description));
	}

	/// <summary>Declares the multipart form the route reads.</summary>
	public static RouteHandlerBuilder TakesForm(this RouteHandlerBuilder builder, params FormField[] fields)
	{
		return builder.WithMetadata(new RequestForm(fields));
	}

	/// <summary>Declares the refusals of the object the route asks, value by value; a value that is <c>Denied</c> is the 403 for lack of privileges.</summary>
	/// <param name="builder">The route.</param>
	/// <param name="outcomes">The values of the outcome enums the route can answer with; <c>Ok</c> is not listed.</param>
	public static RouteHandlerBuilder Refuses(this RouteHandlerBuilder builder, params Enum[] outcomes)
	{
		return builder.WithMetadata(new RouteRefusals(outcomes));
	}

	/// <summary>Declares the refusals the host itself makes on the route, from <see cref="RestErrors"/>.</summary>
	public static RouteHandlerBuilder Fails(this RouteHandlerBuilder builder, params ApiError[] errors)
	{
		return builder.WithMetadata(new RouteFailures(errors));
	}

	/// <summary>Declares a business error the route can answer with because the rules of the system raise it.</summary>
	/// <typeparam name="TException">The exception the rules raise.</typeparam>
	public static RouteHandlerBuilder Throws<TException>(this RouteHandlerBuilder builder)
		where TException : BasilException
	{
		return builder.WithMetadata(new RouteThrows(typeof(TException)));
	}

	/// <summary>Declares business errors the route can answer with because the rules of the system raise them.</summary>
	public static RouteHandlerBuilder Throws(this RouteHandlerBuilder builder, IEnumerable<Type> exceptions)
	{
		foreach (var exception in exceptions) builder.WithMetadata(new RouteThrows(exception));

		return builder;
	}

	/// <summary>Declares the events a live route sends, besides the ones every stream sends.</summary>
	public static RouteHandlerBuilder Emits(this RouteHandlerBuilder builder, params StreamEvent[] events)
	{
		return builder.WithMetadata(new RouteEvents(events));
	}
}

public sealed record ResponseData(Type Type, bool IsList, int Status = 200, string? Description = null,
	bool Nullable = false);

public sealed record RequestBody(Type Type, bool Required = true);

public sealed record ResponseFile(string Description, IReadOnlyList<string> ContentTypes);

public sealed record ResponseRedirect(string Description);

public sealed record SettingsShape(bool All);

public sealed record ResponseEmpty(int Status, string Description);

public sealed record RequestForm(IReadOnlyList<FormField> Fields);

/// <summary>One field of a multipart form.</summary>
/// <param name="Name">The name of the field.</param>
/// <param name="Description">What the field holds.</param>
/// <param name="Required">Whether the route refuses a form without it.</param>
/// <param name="IsFile">Whether the field is the uploaded file rather than text.</param>
public sealed record FormField(string Name, string Description, bool Required = false, bool IsFile = false);

public sealed record RouteRefusals(IReadOnlyList<Enum> Outcomes);

public sealed record RouteFailures(IReadOnlyList<ApiError> Errors);

public sealed record RouteThrows(Type Exception);

public sealed record RouteEvents(IReadOnlyList<StreamEvent> Events);

/// <summary>One kind of event a live route sends.</summary>
/// <param name="Name">The name of the event, as in the <c>event:</c> line.</param>
/// <param name="Data">The type of what the event carries as its JSON <c>data</c>.</param>
/// <param name="Description">What the event tells and when it is sent.</param>
/// <param name="IsList">Whether <c>data</c> is an array of the type, as a bundle of changes is.</param>
public sealed record StreamEvent(string Name, Type Data, string Description, bool IsList = false);
