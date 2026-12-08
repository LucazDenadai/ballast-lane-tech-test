using TaskBoard.Domain.Users;

namespace TaskBoard.Domain.Tests.Users;

public class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidData_NormalizesEmailAndTrimsName()
    {
        var user = User.Create("  John.Doe@Example.COM ", "  John Doe ", "hash", Now);

        user.Email.ShouldBe("john.doe@example.com");
        user.Name.ShouldBe("John Doe");
        user.PasswordHash.ShouldBe("hash");
        user.CreatedAt.ShouldBe(Now);
    }

    [Fact]
    public void Create_GivesEachUserANewVersion7Id()
    {
        var first = User.Create("a@example.com", "A", "hash", Now);
        var second = User.Create("b@example.com", "B", "hash", Now);

        first.Id.Version.ShouldBe(7);
        second.Id.ShouldNotBe(first.Id);
    }

    [Theory]
    [InlineData("john@example.com", true)]
    [InlineData(" John@Example.com ", true)]
    [InlineData("", false)]
    [InlineData("john", false)]
    [InlineData("@example.com", false)]
    [InlineData("john@", false)]
    [InlineData("john@@example.com", false)]
    [InlineData("john doe@example.com", false)]
    public void IsValidEmail_AcceptsOnlyLocalAtDomain(string email, bool expected) =>
        User.IsValidEmail(email).ShouldBe(expected);

    [Fact]
    public void IsValidEmail_RejectsMoreThanTheMaximumLength()
    {
        var email = new string('a', User.EmailMaxLength - "@x.io".Length + 1) + "@x.io";

        User.IsValidEmail(email).ShouldBeFalse();
    }

    [Theory]
    [InlineData("John", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void IsValidName_RequiresNonBlankText(string name, bool expected) =>
        User.IsValidName(name).ShouldBe(expected);

    [Fact]
    public void IsValidName_RejectsMoreThanTheMaximumLength() =>
        User.IsValidName(new string('a', User.NameMaxLength + 1)).ShouldBeFalse();

    [Theory]
    [InlineData("not-an-email", "John", "hash")]
    [InlineData("john@example.com", " ", "hash")]
    [InlineData("john@example.com", "John", " ")]
    public void Create_WithInvalidData_Throws(string email, string name, string passwordHash) =>
        Should.Throw<ArgumentException>(() => User.Create(email, name, passwordHash, Now));
}
