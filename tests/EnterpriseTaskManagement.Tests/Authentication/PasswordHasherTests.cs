using EnterpriseTaskManagement.Infrastructure.Authentication;

namespace EnterpriseTaskManagement.Tests.Authentication;

public sealed class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void Hash_ProducesSelfDescribingFormat()
    {
        string hash = _hasher.Hash("Correct-Horse-1");

        string[] parts = hash.Split('.');

        Assert.Equal(4, parts.Length);
        Assert.Equal("PBKDF2-SHA256", parts[0]);
        Assert.True(int.Parse(parts[1]) > 0);
        Assert.NotEmpty(parts[2]);
        Assert.NotEmpty(parts[3]);
    }

    [Fact]
    public void Hash_DoesNotContainPlaintext()
    {
        const string password = "Plaintext-Secret-9";

        string hash = _hasher.Hash(password);

        Assert.DoesNotContain(password, hash, StringComparison.Ordinal);
    }

    [Fact]
    public void Hash_UsesRandomSalt()
    {
        string first = _hasher.Hash("same-password");
        string second = _hasher.Hash("same-password");

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Verify_AcceptsCorrectPassword()
    {
        string hash = _hasher.Hash("Correct-Horse-1");

        Assert.True(_hasher.Verify("Correct-Horse-1", hash));
    }

    [Fact]
    public void Verify_RejectsWrongPassword()
    {
        string hash = _hasher.Hash("Correct-Horse-1");

        Assert.False(_hasher.Verify("correct-horse-1", hash));
        Assert.False(_hasher.Verify("something-else", hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("PBKDF2-SHA256.notanint.c2FsdA==.c3Vi")]
    [InlineData("PBKDF2-SHA256.1000.!!!.!!!")]
    [InlineData("PBKDF2-SHA256.1000..")]
    public void Verify_RejectsMalformedHash(string hash)
    {
        Assert.False(_hasher.Verify("Correct-Horse-1", hash));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Hash_RejectsEmptyPassword(string? password)
    {
        Assert.ThrowsAny<ArgumentException>(() => _hasher.Hash(password!));
    }
}
