using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;

namespace Portal.Infrastructure.Services;

public class InvitationTokenService(IOptions<JwtOptions> options) : IInvitationTokenService
{
    public string Create(Guid invitationId)
    {
        var mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(options.Value.Key), invitationId.ToByteArray());
        var raw = Convert.ToBase64String(invitationId.ToByteArray().Concat(mac).ToArray());
        return raw.Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    public string Hash(string rawToken)
    {
        return RefreshTokenService.Hash(rawToken);
    }
}
