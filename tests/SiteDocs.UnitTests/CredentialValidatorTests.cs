using Microsoft.Extensions.Options;
using SiteDocs.Application.Auth;

namespace SiteDocs.UnitTests;

public sealed class CredentialValidatorTests
{
    private readonly CredentialValidator _sut = new(Options.Create(new AuthOptions { Username = "demo4", Password = "s3cret" }));

    [Fact]
    public void Accepts_the_configured_pair() => Assert.True(_sut.IsValid("demo4", "s3cret"));

    [Theory]
    [InlineData("demo4", "wrong")]
    [InlineData("other", "s3cret")]
    [InlineData("DEMO4", "s3cret")]   // usernames are case-sensitive: one exact pair
    [InlineData("demo4", "s3cret ")]
    [InlineData("", "")]
    public void Rejects_anything_else(string username, string password) => Assert.False(_sut.IsValid(username, password));
}
