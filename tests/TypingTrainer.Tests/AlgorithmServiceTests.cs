using TypingTrainer.BLL.Services;
using TypingTrainer.Domain.Entities;

namespace TypingTrainer.Tests;

[TestClass]
public class AlgorithmServiceTests
{
    private readonly AlgorithmService _service = new();

    [TestMethod]
    public void CompareTexts_IdenticalTexts_ReturnsZeroDistanceAndHundredPercentSimilarity()
    {
        var target = "hello world";
        var actual = "hello world";

        var result = _service.CompareTexts(target, actual);

        Assert.AreEqual(0, result.LevenshteinDistance);
        Assert.AreEqual(0, result.Substitutions);
        Assert.AreEqual(0, result.Insertions);
        Assert.AreEqual(0, result.Deletions);
        Assert.AreEqual(100.0, result.SimilarityPercentage);
    }

    [TestMethod]
    public void CompareTexts_BothEmpty_ReturnsZeroDistanceAndHundredPercentSimilarity()
    {
        var result = _service.CompareTexts(string.Empty, string.Empty);

        Assert.AreEqual(0, result.LevenshteinDistance);
        Assert.AreEqual(0, result.Substitutions);
        Assert.AreEqual(0, result.Insertions);
        Assert.AreEqual(0, result.Deletions);
        Assert.AreEqual(100.0, result.SimilarityPercentage);
    }

    [TestMethod]
    public void CompareTexts_BothNull_HandledAsEmptyStrings()
    {
        var result = _service.CompareTexts(null!, null!);

        Assert.AreEqual(0, result.LevenshteinDistance);
        Assert.AreEqual(100.0, result.SimilarityPercentage);
    }

    [TestMethod]
    public void CompareTexts_SingleSubstitution_DetectsSubstitutionAccurately()
    {
        var target = "cat";
        var actual = "car";

        var result = _service.CompareTexts(target, actual);

        Assert.AreEqual(1, result.LevenshteinDistance);
        Assert.AreEqual(1, result.Substitutions);
        Assert.AreEqual(0, result.Insertions);
        Assert.AreEqual(0, result.Deletions);
    }

    [TestMethod]
    public void CompareTexts_SingleInsertion_DetectsInsertionAccurately()
    {
        var target = "test";
        var actual = "tests";

        var result = _service.CompareTexts(target, actual);

        Assert.AreEqual(1, result.LevenshteinDistance);
        Assert.AreEqual(0, result.Substitutions);
        Assert.AreEqual(1, result.Insertions);
        Assert.AreEqual(0, result.Deletions);
    }

    [TestMethod]
    public void CompareTexts_SingleDeletion_DetectsDeletionAccurately()
    {
        var target = "tests";
        var actual = "test";

        var result = _service.CompareTexts(target, actual);

        Assert.AreEqual(1, result.LevenshteinDistance);
        Assert.AreEqual(0, result.Substitutions);
        Assert.AreEqual(0, result.Insertions);
        Assert.AreEqual(1, result.Deletions);
    }

    [TestMethod]
    public void QuickSort_SortedArray_MaintainsSortedOrder()
    {
        var items = new List<int> { 1, 2, 3, 4, 5, 6, 7 };
        _service.QuickSort(items, Comparer<int>.Default);

        CollectionAssert.AreEqual(new List<int> { 1, 2, 3, 4, 5, 6, 7 }, items);
    }

    [TestMethod]
    public void QuickSort_ReversedArray_SortsCorrectly()
    {
        var items = new List<int> { 7, 6, 5, 4, 3, 2, 1 };
        _service.QuickSort(items, Comparer<int>.Default);

        CollectionAssert.AreEqual(new List<int> { 1, 2, 3, 4, 5, 6, 7 }, items);
    }

    [TestMethod]
    public void QuickSort_MassiveDuplicates_DutchNationalFlagRunsWithoutStackOverflow()
    {
        var items = Enumerable.Repeat(42, 1000).ToList();
        _service.QuickSort(items, Comparer<int>.Default);

        Assert.AreEqual(1000, items.Count);
        Assert.IsTrue(items.All(x => x == 42));
    }

    [TestMethod]
    public void QuickSort_TailCallOptimization_SortsLargeDescendingArray()
    {
        const int count = 5000;
        var list = Enumerable.Range(1, count).Reverse().ToList();
        _service.QuickSort(list, Comparer<int>.Default);

        for (int i = 0; i < count; i++)
        {
            Assert.AreEqual(i + 1, list[i]);
        }
    }

    [TestMethod]
    public void QuickSort_EmptyAndSingleElement_HandledGracefully()
    {
        var empty = new List<int>();
        _service.QuickSort(empty, Comparer<int>.Default);
        Assert.AreEqual(0, empty.Count);

        var single = new List<int> { 10 };
        _service.QuickSort(single, Comparer<int>.Default);
        Assert.AreEqual(1, single.Count);
        Assert.AreEqual(10, single[0]);
    }

    [TestMethod]
    public void PrefixTrie_PopulateAndSearch_FindsPrefixesCaseInsensitively()
    {
        var words = new[] { "Apple", "application", "Apply", "banana", "Band" };
        _service.PopulateTrie(words);

        var results = _service.SearchWordsByPrefix("app", limit: 5);

        Assert.AreEqual(3, results.Count);
        CollectionAssert.Contains(results.ToList(), "apple");
        CollectionAssert.Contains(results.ToList(), "application");
        CollectionAssert.Contains(results.ToList(), "apply");
    }

    [TestMethod]
    public void PrefixTrie_PopulateWithPunctuation_CleansAndFindsWords()
    {
        var rawWords = new[] { "Привет,", "мир!", "как...", "«дела»?", "тренажер;" };
        _service.PopulateTrie(rawWords);

        var resПривет = _service.SearchWordsByPrefix("прив");
        Assert.AreEqual(1, resПривет.Count);
        Assert.AreEqual("привет", resПривет[0]);

        var resМир = _service.SearchWordsByPrefix("мир");
        Assert.AreEqual(1, resМир.Count);
        Assert.AreEqual("мир", resМир[0]);

        var resДела = _service.SearchWordsByPrefix("дел");
        Assert.AreEqual(1, resДела.Count);
        Assert.AreEqual("дела", resДела[0]);
    }

    [TestMethod]
    public void PrefixTrie_SearchNonexistentPrefix_ReturnsEmptyList()
    {
        _service.PopulateTrie(new[] { "cat", "dog" });
        var results = _service.SearchWordsByPrefix("xyz");

        Assert.AreEqual(0, results.Count);
    }

    [TestMethod]
    public void CalculateSlidingWindow_EmptyTelemetry_ReturnsEmptyList()
    {
        var empty = Array.Empty<KeystrokeTelemetry>();
        var points = _service.CalculateSlidingWindow(empty);

        Assert.AreEqual(0, points.Count);
    }

    [TestMethod]
    public void CalculateSlidingWindow_ValidTelemetry_ComputesWpmAndAccuracy()
    {
        var telemetry = new List<KeystrokeTelemetry>();
        for (int i = 0; i < 50; i++)
        {
            telemetry.Add(new KeystrokeTelemetry
            {
                CharIndex = i,
                ExpectedChar = "a",
                ActualChar = "a",
                IsCorrect = true,
                TimestampOffsetMs = i * 200 // 10 seconds total
            });
        }

        var points = _service.CalculateSlidingWindow(telemetry, windowSeconds: 5);

        Assert.IsTrue(points.Count > 0);
        Assert.IsTrue(points.All(p => p.Accuracy == 100.0));
        Assert.IsTrue(points.All(p => p.Wpm > 0));
    }

    [TestMethod]
    public void CalculateSlidingWindow_ShortSessionUnderFiveSeconds_ProducesValidPoints()
    {
        // Session duration: 3 seconds (under default window of 5 seconds)
        var telemetry = new List<KeystrokeTelemetry>();
        for (int i = 0; i < 15; i++)
        {
            telemetry.Add(new KeystrokeTelemetry
            {
                CharIndex = i,
                ExpectedChar = "c",
                ActualChar = "c",
                IsCorrect = true,
                TimestampOffsetMs = i * 200 // 0 to 2800ms
            });
        }

        var points = _service.CalculateSlidingWindow(telemetry, windowSeconds: 5);

        Assert.IsTrue(points.Count >= 2, $"Expected at least 2 points for a 3-second test, got {points.Count}");
        Assert.IsTrue(points.All(p => p.Wpm > 0));
        Assert.IsTrue(points.All(p => p.Accuracy == 100.0));
    }
}
