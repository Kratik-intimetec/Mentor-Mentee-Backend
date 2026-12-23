using System.Globalization;
using System.Security.Claims;
using MentorMenteePlatform.Application.Models;
using MentorMenteePlatform.Test.Helpers;
using Moq;
using Newtonsoft.Json;
using NUnit.Framework;

namespace MentorMenteePlatform.Test;

public class ServicesTestBase
{
    public int UserId { get; private set; }
    public ClaimsPrincipal UserPrincipal { get; private set; } = null!;
    public Dictionary<string, object> DataDictionary { get; private set; } = null!;
    public JwtSettings JwtSettings { get; private set; } = TestJwtSettings.Default;

    protected string InvalidCredentialsMessage => DataDictionary["InvalidCredentialsMessage"].ToString()!;

    [SetUp]
    public void InitialSetup()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data.json");
        var json = File.ReadAllText(path);
        DataDictionary = JsonConvert.DeserializeObject<Dictionary<string, object>>(json)
            ?? throw new InvalidOperationException("Test data.json could not be loaded.");

        UserId = Convert.ToInt32(DataDictionary["UserId"], CultureInfo.InvariantCulture);
        var email = DataDictionary["Email"].ToString()!;
        var fullName = DataDictionary["FullName"].ToString()!;

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, UserId.ToString(CultureInfo.InvariantCulture)),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Name, fullName)
        ],
        authenticationType: "Test");

        UserPrincipal = new ClaimsPrincipal(identity);
    }

    protected static HashSet<string> CollectInvokedMethodNames(Mock mock)
    {
        var names = new HashSet<string>();
        foreach (var invocation in mock.Invocations)
        {
            names.Add(invocation.Method.Name);
        }

        return names;
    }
}
