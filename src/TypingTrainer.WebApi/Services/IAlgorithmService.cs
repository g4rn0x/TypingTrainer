using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Models;

namespace TypingTrainer.WebApi.Services;

public record TextComparisonResult(
    int LevenshteinDistance,
    int Substitutions,
    int Insertions,
    int Deletions,
    double SimilarityPercentage
);

public record SlidingWindowPoint(
    double SecondOffset,
    double Wpm,
    double Accuracy
);

public interface IAlgorithmService
{
    TextComparisonResult CompareTexts(string target, string actual);
    void QuickSort<T>(IList<T> items, IComparer<T> comparer);
    void PopulateTrie(IEnumerable<string> words);
    IReadOnlyList<string> SearchWordsByPrefix(string prefix, int limit = 10);
    IReadOnlyList<SlidingWindowPoint> CalculateSlidingWindow(IReadOnlyList<KeystrokeTelemetry> telemetry, int windowSeconds = 5);
}

