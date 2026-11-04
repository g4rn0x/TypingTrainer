using System.Collections.Concurrent;
using TypingTrainer.Domain.Entities;

namespace TypingTrainer.WebApi.Services;

public class AlgorithmService : IAlgorithmService
{
    private class TrieNode
    {
        public ConcurrentDictionary<char, TrieNode> Children { get; } = new();
        public bool IsEndOfWord { get; set; }
    }

    private readonly TrieNode _trieRoot = new();

    public TextComparisonResult CompareTexts(string target, string actual)
    {
        target ??= string.Empty;
        actual ??= string.Empty;

        var n = target.Length;
        var m = actual.Length;

        if (n == 0)
        {
            return new TextComparisonResult(m, 0, m, 0, m == 0 ? 100.0 : 0.0);
        }

        if (m == 0)
        {
            return new TextComparisonResult(n, 0, 0, n, 0.0);
        }

        var dp = new int[n + 1, m + 1];

        for (var i = 0; i <= n; i++)
            dp[i, 0] = i;

        for (var j = 0; j <= m; j++)
            dp[0, j] = j;

        for (var i = 1; i <= n; i++)
        {
            for (var j = 1; j <= m; j++)
            {
                var cost = target[i - 1] == actual[j - 1] ? 0 : 1;
                var deletion = dp[i - 1, j] + 1;
                var insertion = dp[i, j - 1] + 1;
                var substitution = dp[i - 1, j - 1] + cost;

                dp[i, j] = Math.Min(Math.Min(deletion, insertion), substitution);
            }
        }

        var distance = dp[n, m];

        var substitutions = 0;
        var insertions = 0;
        var deletions = 0;

        var currI = n;
        var currJ = m;

        while (currI > 0 || currJ > 0)
        {
            if (currI > 0 && currJ > 0 && target[currI - 1] == actual[currJ - 1])
            {
                currI--;
                currJ--;
            }
            else if (currI > 0 && currJ > 0 && dp[currI, currJ] == dp[currI - 1, currJ - 1] + 1)
            {
                substitutions++;
                currI--;
                currJ--;
            }
            else if (currJ > 0 && dp[currI, currJ] == dp[currI, currJ - 1] + 1)
            {
                insertions++;
                currJ--;
            }
            else if (currI > 0 && dp[currI, currJ] == dp[currI - 1, currJ] + 1)
            {
                deletions++;
                currI--;
            }
            else
            {
                break;
            }
        }

        var maxLen = Math.Max(n, m);
        var similarity = maxLen > 0 ? Math.Round((1.0 - (double)distance / maxLen) * 100.0, 2) : 100.0;

        return new TextComparisonResult(distance, substitutions, insertions, deletions, Math.Max(0.0, similarity));
    }

    public void QuickSort<T>(IList<T> items, IComparer<T> comparer)
    {
        if (items == null || items.Count <= 1)
            return;

        QuickSortInternal(items, 0, items.Count - 1, comparer);
    }

    private static void QuickSortInternal<T>(IList<T> items, int left, int right, IComparer<T> comparer)
    {
        if (left >= right)
            return;

        var pivotIndex = Partition(items, left, right, comparer);
        QuickSortInternal(items, left, pivotIndex - 1, comparer);
        QuickSortInternal(items, pivotIndex + 1, right, comparer);
    }

    private static int Partition<T>(IList<T> items, int left, int right, IComparer<T> comparer)
    {
        var mid = left + (right - left) / 2;
        var pivot = items[mid];

        Swap(items, mid, right);

        var storeIndex = left;
        for (var i = left; i < right; i++)
        {
            if (comparer.Compare(items[i], pivot) <= 0)
            {
                Swap(items, i, storeIndex);
                storeIndex++;
            }
        }

        Swap(items, storeIndex, right);
        return storeIndex;
    }

    private static void Swap<T>(IList<T> items, int i, int j)
    {
        (items[i], items[j]) = (items[j], items[i]);
    }

    public void PopulateTrie(IEnumerable<string> words)
    {
        foreach (var word in words)
        {
            if (string.IsNullOrWhiteSpace(word))
                continue;

            var node = _trieRoot;
            foreach (var ch in word.Trim().ToLowerInvariant())
            {
                node = node.Children.GetOrAdd(ch, _ => new TrieNode());
            }
            node.IsEndOfWord = true;
        }
    }

    public IReadOnlyList<string> SearchWordsByPrefix(string prefix, int limit = 10)
    {
        if (string.IsNullOrWhiteSpace(prefix))
            return Array.Empty<string>();

        prefix = prefix.Trim().ToLowerInvariant();
        var node = _trieRoot;

        foreach (var ch in prefix)
        {
            if (!node.Children.TryGetValue(ch, out var nextNode))
                return Array.Empty<string>();
            node = nextNode;
        }

        var results = new List<string>();
        CollectWords(node, prefix, results, limit);
        return results;
    }

    private static void CollectWords(TrieNode node, string currentPrefix, List<string> results, int limit)
    {
        if (results.Count >= limit)
            return;

        if (node.IsEndOfWord)
            results.Add(currentPrefix);

        foreach (var (ch, child) in node.Children.OrderBy(kv => kv.Key))
        {
            CollectWords(child, currentPrefix + ch, results, limit);
            if (results.Count >= limit)
                break;
        }
    }

    public IReadOnlyList<SlidingWindowPoint> CalculateSlidingWindow(IReadOnlyList<KeystrokeTelemetry> telemetry, int windowSeconds = 5)
    {
        if (telemetry == null || telemetry.Count == 0)
            return Array.Empty<SlidingWindowPoint>();

        var sorted = telemetry.OrderBy(t => t.TimestampOffsetMs).ToList();
        var minTime = sorted[0].TimestampOffsetMs;
        var maxTime = sorted[^1].TimestampOffsetMs;
        var totalDurationSec = (maxTime - minTime) / 1000.0;

        if (totalDurationSec < 1.0)
            return Array.Empty<SlidingWindowPoint>();

        var points = new List<SlidingWindowPoint>();
        var windowMs = windowSeconds * 1000.0;

        for (var t = windowMs; t <= (maxTime - minTime) + 1000.0; t += 1000.0)
        {
            var windowStart = t - windowMs;
            var windowEnd = t;

            var windowKeys = sorted
                .Where(k => (k.TimestampOffsetMs - minTime) >= windowStart && (k.TimestampOffsetMs - minTime) <= windowEnd)
                .ToList();

            if (windowKeys.Count == 0)
                continue;

            var correctCount = windowKeys.Count(k => k.IsCorrect);
            var accuracy = Math.Round((double)correctCount / windowKeys.Count * 100.0, 1);
            var words = windowKeys.Count / 5.0;
            var minutes = windowSeconds / 60.0;
            var wpm = Math.Round(words / minutes, 1);

            points.Add(new SlidingWindowPoint(Math.Round(t / 1000.0, 1), wpm, accuracy));
        }

        return points;
    }
}
