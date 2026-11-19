using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Models;

namespace TypingTrainer.BLL.Services;

public interface IAlgorithmService
{
    TextComparisonResult CompareTexts(string target, string actual);
    void QuickSort<T>(IList<T> items, IComparer<T> comparer);
    void PopulateTrie(IEnumerable<string> words);
    IReadOnlyList<string> SearchWordsByPrefix(string prefix, int limit = 10);
    IReadOnlyList<SlidingWindowPoint> CalculateSlidingWindow(IReadOnlyList<KeystrokeTelemetry> telemetry, int windowSeconds = 5);
}
