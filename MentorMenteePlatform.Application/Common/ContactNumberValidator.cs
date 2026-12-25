using System.Text.RegularExpressions;
using MentorMenteePlatform.Application.Constants;

namespace MentorMenteePlatform.Application.Common;

public static partial class ContactNumberValidator
{
    public static string? Validate(string? contactNumber, IAppStrings appStrings)
    {
        if (string.IsNullOrWhiteSpace(contactNumber))
        {
            return appStrings.ContactNumberRequired;
        }

        if (!ExactDigitPattern().IsMatch(contactNumber))
        {
            return appStrings.InvalidContactNumber;
        }

        return null;
    }

    [GeneratedRegex(AppStrings.ContactNumberPattern)]
    private static partial Regex ExactDigitPattern();
}
