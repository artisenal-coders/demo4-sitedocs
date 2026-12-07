namespace SiteDocs.Application.Auth;

public interface ICredentialValidator
{
    bool IsValid(string username, string password);
}
