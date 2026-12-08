using TaskBoard.Domain.Users;

namespace TaskBoard.Domain.Tests.Users;

public class RefreshTokenTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);
    private static readonly string Hash = new('a', RefreshToken.TokenHashLength);
    private static readonly Guid UserId = Guid.CreateVersion7();

    [Fact]
    public void Create_StoresTheHashAndExpiresAfterTheLifetime()
    {
        var token = RefreshToken.Create(UserId, Hash, Now, TimeSpan.FromDays(7));

        token.Id.Version.ShouldBe(7);
        token.UserId.ShouldBe(UserId);
        token.TokenHash.ShouldBe(Hash);
        token.CreatedAt.ShouldBe(Now);
        token.ExpiresAt.ShouldBe(Now.AddDays(7));
        token.RevokedAt.ShouldBeNull();
        token.ReplacedById.ShouldBeNull();
    }

    [Fact]
    public void IsActive_UntilItExpires()
    {
        var token = RefreshToken.Create(UserId, Hash, Now, TimeSpan.FromDays(7));

        token.IsActive(Now).ShouldBeTrue();
        token.IsActive(Now.AddDays(7).AddTicks(-1)).ShouldBeTrue();
        token.IsActive(Now.AddDays(7)).ShouldBeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("gggggggggggggggggggggggggggggggggggggggggggggggggggggggggggggggg")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public void Create_WithAHashThatIsNotSha256Hex_Throws(string hash) =>
        Should.Throw<ArgumentException>(() => RefreshToken.Create(UserId, hash, Now, TimeSpan.FromDays(7)));

    [Fact]
    public void Create_WithoutAUser_Throws() =>
        Should.Throw<ArgumentException>(() => RefreshToken.Create(Guid.Empty, Hash, Now, TimeSpan.FromDays(7)));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithALifetimeThatIsNotPositive_Throws(int days) =>
        Should.Throw<ArgumentOutOfRangeException>(() => RefreshToken.Create(UserId, Hash, Now, TimeSpan.FromDays(days)));
}
