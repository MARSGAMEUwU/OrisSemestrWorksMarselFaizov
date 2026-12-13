namespace MiniHttpServer.Services.Cards;

internal sealed record Attributes(string? Kind, int? AttackRange, int? BaseHealth, string? VictoryCondition, bool RevealedAtStart, int? StartingHealthBonus);
