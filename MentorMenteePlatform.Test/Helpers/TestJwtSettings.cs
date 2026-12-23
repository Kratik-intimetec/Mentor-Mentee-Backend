using MentorMenteePlatform.Application.Models;

namespace MentorMenteePlatform.Test.Helpers;

public static class TestJwtSettings
{
    public const string Key = "MentorMenteePlatform_TestSecret_Key_32chars!";

    public static JwtSettings Default => new()
    {
        Key = Key,
        Issuer = "MentorMenteePlatform",
        Audience = "MentorMenteePlatformClient",
        ExpiryMinutes = 60
    };
}
