using MentorMenteePlatform.Application.DTOs;
using MentorMenteePlatform.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace MentorMenteePlatform.Test.Integration;

public class MentorMenteeWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = Guid.NewGuid().ToString("N");
    public Mock<ICertificateVerifier> CertificateVerifier { get; } = new();

    public MentorMenteeWebApplicationFactory()
    {
        CertificateVerifier
            .Setup(x => x.VerifyAsync(
                It.IsAny<Stream>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CertificateVerificationResult
            {
                IsCertificate = true,
                MatchesSkill = true,
                Reason = "accepted"
            });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Testing:DatabaseName"] = _databaseName
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ICertificateVerifier>();
            services.AddSingleton(CertificateVerifier.Object);
        });
    }
}
