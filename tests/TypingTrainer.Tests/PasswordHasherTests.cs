using TypingTrainer.BLL.Security;

namespace TypingTrainer.Tests;

[TestClass]
public class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [TestMethod]
    public void HashPassword_GeneratesValidHashAndSalt()
    {
        var password = "MySecurePassword123!";
        var (hash, salt) = _hasher.HashPassword(password);

        Assert.IsNotNull(hash);
        Assert.IsNotNull(salt);
        Assert.AreEqual(64, hash.Length); // 512 bits
        Assert.AreEqual(16, salt.Length); // 128 bits
    }

    [TestMethod]
    public void VerifyPassword_CorrectPassword_ReturnsTrue()
    {
        var password = "SecretPassword456";
        var (hash, salt) = _hasher.HashPassword(password);

        var isValid = _hasher.VerifyPassword(password, hash, salt);

        Assert.IsTrue(isValid);
    }

    [TestMethod]
    public void VerifyPassword_WrongPassword_ReturnsFalse()
    {
        var password = "SecretPassword456";
        var (hash, salt) = _hasher.HashPassword(password);

        var isValid = _hasher.VerifyPassword("IncorrectPassword", hash, salt);

        Assert.IsFalse(isValid);
    }

    [TestMethod]
    public void HashPassword_SamePasswordHashedTwice_ProducesDifferentSaltsAndHashes()
    {
        var password = "IdenticalInputPassword";
        var (hash1, salt1) = _hasher.HashPassword(password);
        var (hash2, salt2) = _hasher.HashPassword(password);

        CollectionAssert.AreNotEqual(salt1, salt2);
        CollectionAssert.AreNotEqual(hash1, hash2);

        Assert.IsTrue(_hasher.VerifyPassword(password, hash1, salt1));
        Assert.IsTrue(_hasher.VerifyPassword(password, hash2, salt2));
    }
}
