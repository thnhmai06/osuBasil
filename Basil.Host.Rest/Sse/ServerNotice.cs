namespace Basil.Host.Rest.Sse;

/// <summary>The last event of every stream when the server shuts down.</summary>
/// <param name="State">What the server is doing; <c>shuttingDown</c> is the one value.</param>
public sealed record ServerNotice(string State)
{
	public const string ShuttingDown = "shuttingDown";
}
