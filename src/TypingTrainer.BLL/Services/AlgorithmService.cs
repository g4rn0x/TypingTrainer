using System.Collections.Concurrent;
using TypingTrainer.Domain.Entities;
using TypingTrainer.Domain.Models;

namespace TypingTrainer.BLL.Services;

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

        if (n == 0 && m == 0)
        {
            return new TextComparisonResult(0, 0, 0, 0, 100.0);
        }

        if (n == 0)
        {
            return new TextComparisonResult(m, 0, m, 0, 0.0);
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

        comparer ??= Comparer<T>.Default;
        QuickSortInternal(items, 0, items.Count - 1, comparer);
    }

    private static void QuickSortInternal<T>(IList<T> items, int left, int right, IComparer<T> comparer)
    {
        while (left < right)
        {
            // Dutch National Flag 3-way partitioning
            int mid = left + (right - left) / 2;
            var pivot = items[mid];

            int lt = left;
            int gt = right;
            int i = left;

            while (i <= gt)
            {
                int cmp = comparer.Compare(items[i], pivot);
                if (cmp < 0)
                {
                    Swap(items, lt, i);
                    lt++;
                    i++;
                }
                else if (cmp > 0)
                {
                    Swap(items, i, gt);
                    gt--;
                }
                else
                {
                    i++;
                }
            }

            // Recurse into the smaller partition to guarantee strictly O(log N) stack frames
            if (lt - 1 - left < right - (gt + 1))
            {
                QuickSortInternal(items, left, lt - 1, comparer);
                left = gt + 1;
            }
            else
            {
                QuickSortInternal(items, gt + 1, right, comparer);
                right = lt - 1;
            }
        }
    }

    private static void Swap<T>(IList<T> items, int i, int j)
    {
        if (i == j) return;
        (items[i], items[j]) = (items[j], items[i]);
    }

    private static readonly char[] PunctuationChars = { '.', ',', '!', '?', ';', ':', '—', '-', '"', '\'', '(', ')', '[', ']', '{', '}', '«', '»', '…', '`' };

    public void PopulateTrie(IEnumerable<string> words)
    {
        if (words == null) return;

        foreach (var rawWord in words)
        {
            if (string.IsNullOrWhiteSpace(rawWord))
                continue;

            var cleaned = rawWord.Trim().Trim(PunctuationChars).ToLowerInvariant();
            if (string.IsNullOrEmpty(cleaned))
                continue;

            var node = _trieRoot;
            foreach (var ch in cleaned)
            {
                node = node.Children.GetOrAdd(ch, _ => new TrieNode());
            }
            node.IsEndOfWord = true;
        }
    }

    public IReadOnlyList<string> SearchWordsByPrefix(string prefix, int limit = 10)
    {
        if (string.IsNullOrWhiteSpace(prefix) || limit <= 0)
            return Array.Empty<string>();

        prefix = prefix.Trim().Trim(PunctuationChars).ToLowerInvariant();
        if (string.IsNullOrEmpty(prefix))
            return Array.Empty<string>();

        var clampedLimit = Math.Clamp(limit, 1, 100);
        var node = _trieRoot;

        foreach (var ch in prefix)
        {
            if (!node.Children.TryGetValue(ch, out var nextNode))
                return Array.Empty<string>();
            node = nextNode;
        }

        var results = new List<string>();
        CollectWords(node, prefix, results, clampedLimit);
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
        var windowMs = Math.Max(1, windowSeconds) * 1000.0;
        var totalDurationMs = maxTime - minTime;

        // Step through telemetry at 1-second cadence, providing metrics even for short tests
        for (var t = 1000.0; t <= totalDurationMs + 500.0; t += 1000.0)
        {
            var windowStart = Math.Max(0.0, t - windowMs);
            var windowEnd = t;

            var windowKeys = sorted
                .Where(k => (k.TimestampOffsetMs - minTime) >= windowStart && (k.TimestampOffsetMs - minTime) <= windowEnd)
                .ToList();

            if (windowKeys.Count == 0)
                continue;

            var correctCount = windowKeys.Count(k => k.IsCorrect);
            var accuracy = Math.Round((double)correctCount / windowKeys.Count * 100.0, 1);
            var effectiveDurationMin = (windowEnd - windowStart) / 60000.0;
            if (effectiveDurationMin <= 0.0)
                continue;

            var words = windowKeys.Count / 5.0;
            var wpm = Math.Round(words / effectiveDurationMin, 1);

            points.Add(new SlidingWindowPoint(Math.Round(t / 1000.0, 1), wpm, accuracy));
        }

        return points;
    }
}
