namespace AppBrief.Contracts.Ai;

public sealed record AISectionOutput(
    string BundleId,
    string SectionId,
    string Title,
    List<AISectionStatement> Statements,
    IReadOnlyList<string> OpenQuestions,
    IReadOnlyList<string> Limitations);

public sealed record AISectionStatement(
    string StatementId,
    string Text,
    string Classification,
    IReadOnlyList<string> FactIds,
    IReadOnlyList<string> ClaimIds,
    double Confidence,
    bool ReviewRequired);
