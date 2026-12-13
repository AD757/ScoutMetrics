using ScoutMetrics.Api.Services.Comparison.Dtos;

namespace ScoutMetrics.Api.Services.Comparison;

public interface IComparisonService
{
    Task<ComparisonDto?> ComparePlayersAsync(int externalIdA, int externalIdB, CancellationToken ct = default);
}
