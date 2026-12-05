using Basil.Application.Rulesets.Messages;
using Basil.Infrastructure.Rulesets.Adapters;
using Mediator;

namespace Basil.Infrastructure.Rulesets.Handlers;

internal sealed class GetRulesetVersionHandler : IRequestHandler<GetRulesetVersion, string>
{
	public ValueTask<string> Handle(GetRulesetVersion request, CancellationToken ct)
	{
		return ValueTask.FromResult(OsuBeatmapAnalyser.RulesetVersion);
	}
}