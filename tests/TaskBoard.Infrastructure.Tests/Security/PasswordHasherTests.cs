using Microsoft.AspNetCore.Identity;

using TaskBoard.Infrastructure.Security;

namespace TaskBoard.Infrastructure.Tests.Security;

public class PasswordHasherTests
{
    private const string Password = "Kanban#Board2026";

    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void Hash_NeverContainsThePassword() =>
        _hasher.Hash(Password).ShouldNotContain(Password);

    [Fact]
    public void Hash_IsSaltedSoTheSamePasswordGivesDifferentHashes() =>
        _hasher.Hash(Password).ShouldNotBe(_hasher.Hash(Password));

    [Fact]
    public void Verify_WithThePasswordThatProducedTheHash_ReturnsTrue() =>
        _hasher.Verify(_hasher.Hash(Password), Password).ShouldBeTrue();

    [Theory]
    [InlineData("Kanban#Board2027")]
    [InlineData("kanban#board2026")]
    [InlineData(" Kanban#Board2026")]
    public void Verify_WithAnyOtherPassword_ReturnsFalse(string otherPassword) =>
        _hasher.Verify(_hasher.Hash(Password), otherPassword).ShouldBeFalse();

    [Fact]
    public void Verify_WithAMalformedHash_ReturnsFalse() =>
        _hasher.Verify("not-a-hash", Password).ShouldBeFalse();

    [Fact]
    public void Hash_IsVerifiableWithTheIdentityV3Format()
    {
        var hash = _hasher.Hash(Password);

        var identity = new PasswordHasher<object>();
        identity.VerifyHashedPassword(new object(), hash, Password).ShouldBe(PasswordVerificationResult.Success);
        identity.VerifyHashedPassword(new object(), hash, "Kanban#Board2027").ShouldBe(PasswordVerificationResult.Failed);
    }
}
