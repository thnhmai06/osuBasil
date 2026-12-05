using Basil.Application.Rulesets.Objects.Events;
using Basil.Application.Rulesets.Ports;
using Basil.Application.Shared.Events;

namespace Basil.Application.Rulesets.Objects;

/// <summary>The osu! rulesets the server calculates with: the results of what they calculate.</summary>
public sealed class RulesetLibrary
{
	internal RulesetLibrary(IEventPublisher<RulesetEvent> events)
	{
		Events = events;
	}

	internal IEventPublisher<RulesetEvent> Events { get; }

	internal void BeatmapCalculated(int beatmapId, BeatmapAnalysis? analysis)
	{
		Events.Publish(new BeatmapCalculated(beatmapId, analysis));
	}

	internal void ScorePerformanceCalculated(Guid key, double? pp)
	{
		Events.Publish(new ScorePerformanceCalculated(key, pp));
	}
}