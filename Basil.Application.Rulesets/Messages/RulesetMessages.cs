using Mediator;

namespace Basil.Application.Rulesets.Messages;

/// <summary>Gets the version of the osu! rulesets the server calculates with.</summary>
public sealed record GetRulesetVersion : IRequest<string>;