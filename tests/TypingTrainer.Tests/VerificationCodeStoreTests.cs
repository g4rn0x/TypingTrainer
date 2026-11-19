using TypingTrainer.WebApi.Services;

namespace TypingTrainer.Tests;

[TestClass]
public class VerificationCodeStoreTests
{
    [TestMethod]
    public void SaveAndVerifyCode_ValidCode_ReturnsTrueAndConsumesCode()
    {
        var store = new VerificationCodeStore();
        var email = "student@bsuir.by";
        var code = "654321";

        store.SaveCode(email, code, TimeSpan.FromMinutes(5));

        // First verification should succeed
        var firstTry = store.VerifyCode(email, code);
        Assert.IsTrue(firstTry);

        // Code must be single-use: second verification of the same code must fail
        var secondTry = store.VerifyCode(email, code);
        Assert.IsFalse(secondTry);
    }

    [TestMethod]
    public void VerifyCode_WrongCode_ReturnsFalseWithoutConsuming()
    {
        var store = new VerificationCodeStore();
        var email = "student@bsuir.by";
        var code = "112233";

        store.SaveCode(email, code, TimeSpan.FromMinutes(5));

        var wrongTry = store.VerifyCode(email, "999999");
        Assert.IsFalse(wrongTry);

        // Correct code should still work afterwards
        var rightTry = store.VerifyCode(email, code);
        Assert.IsTrue(rightTry);
    }

    [TestMethod]
    public void VerifyCode_ExpiredCode_ReturnsFalse()
    {
        var store = new VerificationCodeStore();
        var email = "expired@bsuir.by";
        var code = "123456";

        // Save with negative TTL so it is immediately expired
        store.SaveCode(email, code, TimeSpan.FromSeconds(-5));

        var isVerified = store.VerifyCode(email, code);
        Assert.IsFalse(isVerified);
    }

    [TestMethod]
    public void CleanupExpiredCodes_PrunesExpiredEntries()
    {
        var store = new VerificationCodeStore();
        store.SaveCode("expired1@bsuir.by", "111111", TimeSpan.FromSeconds(-10));
        store.SaveCode("expired2@bsuir.by", "222222", TimeSpan.FromSeconds(-10));
        store.SaveCode("valid@bsuir.by", "333333", TimeSpan.FromMinutes(10));

        var cleanedCount = store.CleanupExpiredCodes();

        Assert.AreEqual(2, cleanedCount);
        Assert.IsTrue(store.VerifyCode("valid@bsuir.by", "333333"));
    }
}
