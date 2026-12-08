using TaskBoard.Application.Users.SignUp;

namespace TaskBoard.Application.Tests.Users.SignUp;

public class PasswordPolicyTests
{
    private const string Email = "john@example.com";

    [Theory]
    [InlineData("Kanban#Board2026")]
    [InlineData("Ünïcödé-Pässwörd-9")]
    [InlineData(" Spaces count 1 ")]
    public void Check_WithAStrongPassword_ReturnsNoErrors(string password) =>
        PasswordPolicy.Check(password, Email).ShouldBeEmpty();

    [Theory]
    [InlineData(PasswordPolicy.MinLength - 1)]
    [InlineData(PasswordPolicy.MaxLength + 1)]
    public void Check_WithALengthOutsideTheLimits_ReturnsTheLengthError(int length)
    {
        var password = "Aa1#" + new string('x', length - 4);

        PasswordPolicy.Check(password, Email).ShouldBe([PasswordPolicy.LengthError]);
    }

    [Theory]
    [InlineData(PasswordPolicy.MinLength)]
    [InlineData(PasswordPolicy.MaxLength)]
    public void Check_WithALengthOnTheLimits_ReturnsNoErrors(int length) =>
        PasswordPolicy.Check("Aa1#" + new string('x', length - 4), Email).ShouldBeEmpty();

    [Theory]
    [InlineData("kanban#board2026", PasswordPolicy.UpperCaseError)]
    [InlineData("KANBAN#BOARD2026", PasswordPolicy.LowerCaseError)]
    [InlineData("Kanban#BoardTwo", PasswordPolicy.DigitError)]
    [InlineData("KanbanBoard2026", PasswordPolicy.SymbolError)]
    public void Check_WithAMissingCharacterKind_ReturnsThatError(string password, string error) =>
        PasswordPolicy.Check(password, Email).ShouldBe([error]);

    [Theory]
    [InlineData("Password123!")]
    [InlineData("pASSWORD123!")]
    public void Check_WithACommonPassword_ReturnsTheCommonPasswordError(string password) =>
        PasswordPolicy.Check(password, Email).ShouldBe([PasswordPolicy.CommonPasswordError]);

    [Theory]
    [InlineData("My-JOHN-board-2026")]
    [InlineData("john#Board2026")]
    public void Check_WithTheEmailLocalPart_ReturnsTheEmailError(string password) =>
        PasswordPolicy.Check(password, Email).ShouldBe([PasswordPolicy.ContainsEmailError]);

    [Theory]
    [InlineData("jo@example.com")]
    [InlineData("not-an-email")]
    [InlineData("")]
    public void Check_WhenTheLocalPartIsShorterThanThreeCharactersOrMissing_IgnoresTheEmailRule(string email) =>
        PasswordPolicy.Check("Not-jo-or-email-1", email).ShouldBeEmpty();

    [Fact]
    public void Check_WithSeveralBrokenRules_ReturnsEveryError() =>
        PasswordPolicy.Check("john", Email).ShouldBe(
        [
            PasswordPolicy.LengthError,
            PasswordPolicy.UpperCaseError,
            PasswordPolicy.DigitError,
            PasswordPolicy.SymbolError,
            PasswordPolicy.ContainsEmailError,
        ]);
}
