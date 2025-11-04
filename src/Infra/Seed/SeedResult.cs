namespace BizOptimizer.Infra.Seed;

public sealed record SeedResult(bool Success, IReadOnlyCollection<string> MissingFiles, IReadOnlyCollection<string> Errors)
{
    public static SeedResult Ok() => new(true, Array.Empty<string>(), Array.Empty<string>());

    public static SeedResult FromMissingFiles(IEnumerable<string> files) =>
        new(false, files.ToArray(), Array.Empty<string>());

    public static SeedResult FromErrors(IEnumerable<string> errors) =>
        new(false, Array.Empty<string>(), errors.ToArray());
}
