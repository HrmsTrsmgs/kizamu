namespace Kizamu.Frontend.Blazor.Infrastructure.Health;

/// <summary>statusの欠落を正常と扱わないため、nullableで読み取ります。</summary>
sealed record HealthResponse(string? Status);
