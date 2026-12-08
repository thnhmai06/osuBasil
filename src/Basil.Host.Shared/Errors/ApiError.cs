namespace Basil.Host.Shared.Errors;

/// <summary>A refusal a host makes on its own: the HTTP status, the stable code and the text a client reads.</summary>
/// <param name="Status">The HTTP status of the answer.</param>
/// <param name="Code">The stable code in <c>errors.code</c>.</param>
/// <param name="Text">The sentence in <c>message</c>.</param>
public sealed record ApiError(int Status, string Code, string Text);
