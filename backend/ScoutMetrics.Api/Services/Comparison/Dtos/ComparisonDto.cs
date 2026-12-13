namespace ScoutMetrics.Api.Services.Comparison.Dtos;

public record ComparisonDto(ScoutMetrics.Api.Services.Players.Dtos.PlayerProfileDto PlayerA, ScoutMetrics.Api.Services.Players.Dtos.PlayerProfileDto PlayerB);
