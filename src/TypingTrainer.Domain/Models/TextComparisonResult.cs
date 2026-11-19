namespace TypingTrainer.Domain.Models;

public record TextComparisonResult(
    int LevenshteinDistance,
    int Substitutions,
    int Insertions,
    int Deletions,
    double SimilarityPercentage
);
