using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;
using Portal.Domain.Entities;

namespace Portal.Application.Features.Credentials.Services;

/// <summary>The address a partner opens.</summary>
public class LinkAddress(ICredentialCrypto crypto, IOptions<AppOptions> app)
{
    public string Of(CredentialLink link)
    {
        var origin = string.IsNullOrWhiteSpace(app.Value.PublicBaseUrl) ? app.Value.FrontendBaseUrl : app.Value.PublicBaseUrl;
        return $"{origin.TrimEnd('/')}/c/{crypto.Token(link.Id, link.TokenNonce)}";
    }
}
