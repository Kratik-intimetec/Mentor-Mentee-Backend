using MentorMenteePlatform.Application.Common;
using MentorMenteePlatform.Application.Constants;

namespace MentorMenteePlatform.Test.Common;

[TestFixture]
public class ContactNumberValidatorTests
{
    private readonly IAppStrings _appStrings = new AppStrings();

    [Test]
    public void Validate_ValidTenDigits_ReturnsNull()
    {
        Assert.That(ContactNumberValidator.Validate("9876543210", _appStrings), Is.Null);
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(null)]
    public void Validate_Empty_ReturnsRequiredMessage(string? value)
    {
        Assert.That(
            ContactNumberValidator.Validate(value, _appStrings),
            Is.EqualTo(AppStrings.ContactNumberRequiredMessage));
    }

    [TestCase("123456789")]
    [TestCase("12345678901")]
    [TestCase("abcdefghij")]
    [TestCase("123 456789")]
    [TestCase("123-4567890")]
    [TestCase("98765@3210")]
    public void Validate_InvalidFormat_ReturnsInvalidMessage(string value)
    {
        Assert.That(
            ContactNumberValidator.Validate(value, _appStrings),
            Is.EqualTo(AppStrings.InvalidContactNumberMessage));
    }
}
