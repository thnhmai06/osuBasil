namespace Basil.Gateway.Limits;

public enum WorkClass : byte
{
	Interactive,

	Listing,

	Upload,

	Live,

	Asset,

	/// <summary>A signed-in client's own recurring request: it counts for concurrency and load and has its own request rate, counted per session.</summary>
	Poll,

	/// <summary>The score lists of the osu! client: counted with the reads, with its own cap, shed only at the one load threshold.</summary>
	Scores
}