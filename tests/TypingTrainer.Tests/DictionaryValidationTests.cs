using TypingTrainer.WebApi.Endpoints;

namespace TypingTrainer.Tests;

[TestClass]
public class DictionaryValidationTests
{
    [TestMethod]
    public void ValidateDictionaryFields_ValidLargeWordPool_AcceptedWithoutWordLimit()
    {
        var manyWords = string.Join(" ", Enumerable.Range(1, 500).Select(i => $"word_{i}"));

        var (isValid, error) = DictionaryEndpoints.ValidateDictionaryFields(
            "Large Vocabulary",
            manyWords,
            "en-US",
            "Intermediate",
            "Words");

        Assert.IsTrue(isValid);
        Assert.IsNull(error);
    }

    [TestMethod]
    public void ValidateDictionaryFields_ConflictingLanguageAndDifficulty_AllowedForAdmin()
    {
        // Russian words tagged as en-US + Advanced, or simple single char tagged as Advanced
        var (isValid1, err1) = DictionaryEndpoints.ValidateDictionaryFields(
            "Русский в EN",
            "дом кот лес",
            "en-US",
            "Advanced",
            "Words");

        var (isValid2, err2) = DictionaryEndpoints.ValidateDictionaryFields(
            "English in RU",
            "simple text here",
            "ru-RU",
            "Beginner",
            "Text");

        Assert.IsTrue(isValid1);
        Assert.IsNull(err1);
        Assert.IsTrue(isValid2);
        Assert.IsNull(err2);
    }

    [TestMethod]
    public void ValidateDictionaryFields_EmptyTitleOrContent_Rejected()
    {
        var (validTitle, errTitle) = DictionaryEndpoints.ValidateDictionaryFields("   ", "some text", "ru-RU", "Beginner", "Words");
        var (validContent, errContent) = DictionaryEndpoints.ValidateDictionaryFields("Title", " \t\n ", "ru-RU", "Beginner", "Words");

        Assert.IsFalse(validTitle);
        Assert.IsNotNull(errTitle);
        Assert.IsFalse(validContent);
        Assert.IsNotNull(errContent);
    }

    [TestMethod]
    public void ValidateDictionaryFields_TitleExceedingMaxLength_Rejected()
    {
        var longTitle = new string('A', 101);
        var (isValid, error) = DictionaryEndpoints.ValidateDictionaryFields(longTitle, "content", "en-US", "Beginner", "Words");

        Assert.IsFalse(isValid);
        Assert.IsNotNull(error);
    }

    [TestMethod]
    public void ValidateDictionaryFields_InvalidEnums_Rejected()
    {
        var (validLang, _) = DictionaryEndpoints.ValidateDictionaryFields("Title", "content", "fr-FR", "Beginner", "Words");
        var (validDiff, _) = DictionaryEndpoints.ValidateDictionaryFields("Title", "content", "ru-RU", "Expert", "Words");
        var (validCat, _) = DictionaryEndpoints.ValidateDictionaryFields("Title", "content", "ru-RU", "Beginner", "Paragraph");

        Assert.IsFalse(validLang);
        Assert.IsFalse(validDiff);
        Assert.IsFalse(validCat);
    }
}
