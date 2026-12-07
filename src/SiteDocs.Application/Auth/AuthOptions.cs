using System.ComponentModel.DataAnnotations;

namespace SiteDocs.Application.Auth;

/// <summary>The single demo login. Set by env vars Auth__Username / Auth__Password; the app refuses to start without them.</summary>
public sealed class AuthOptions
{
    public const string Section = "Auth";

    [Required, StringLength(100)]
    public string Username { get; set; } = "";

    [Required, StringLength(200)]
    public string Password { get; set; } = "";
}
