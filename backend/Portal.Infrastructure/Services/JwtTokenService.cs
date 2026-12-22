using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Portal.Application.Common.Interfaces;
using Portal.Application.Constants;
using Portal.Application.Options;
using Portal.Domain.Entities;

namespace Portal.Infrastructure.Services;

public class JwtTokenService(IOptions<JwtOptions> options, TimeProvider time) : IJwtTokenService
{
    private readonly JwtOptions _o = options.Value;
    private readonly JwtSecurityTokenHandler _handler = new() { MapInboundClaims = false };

    private SigningCredentials Creds => new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_o.Key)), SecurityAlgorithms.HmacSha256);

    public AccessToken CreateAccessToken(AppUser user, IReadOnlyList<string> roles, Guid sessionId, bool staffOnly)
    {
        var expires = time.GetUtcNow().UtcDateTime.AddMinutes(_o.AccessTokenMinutes);
        // Only sub, roles and perm_version (+ jti, sid, name for auditing); never the full permission list.
        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("name", user.FullName),
            new(ApplicationConstant.Claims.PermVersion, user.PermVersion.ToString()),
            new(ApplicationConstant.Claims.SessionId, sessionId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
        };
        claims.AddRange(roles.Select(r => new Claim("role", r)));
        if (staffOnly)
        {
            claims.Add(new Claim(ApplicationConstant.Claims.Scope, ApplicationConstant.Claims.ScopeStaff));
        }

        var token = new JwtSecurityToken(_o.Issuer, _o.Audience, claims, time.GetUtcNow().UtcDateTime, expires, Creds);
        return new AccessToken(_handler.WriteToken(token), expires);
    }

    public string CreateTwoFactorChallenge(Guid userId, bool remember)
    {
        var claims = new[]
        {
            new Claim("sub", userId.ToString()),
            new Claim(ApplicationConstant.Claims.Purpose, ApplicationConstant.Claims.PurposeTwoFactor),
            new Claim("remember", remember ? "1" : "0"),
        };
        var token = new JwtSecurityToken(_o.Issuer, _o.Audience + ":2fa", claims, time.GetUtcNow().UtcDateTime, time.GetUtcNow().UtcDateTime.AddMinutes(_o.ChallengeTokenMinutes), Creds);
        return _handler.WriteToken(token);
    }

    public (Guid UserId, bool Remember)? ReadTwoFactorChallenge(string token)
    {
        try
        {
            var principal = _handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidIssuer = _o.Issuer,
                ValidAudience = _o.Audience + ":2fa",
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_o.Key)),
                ValidateIssuerSigningKey = true,
                ClockSkew = TimeSpan.FromSeconds(_o.ClockSkewSeconds),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            }, out _);
            if (principal.FindFirst(ApplicationConstant.Claims.Purpose)?.Value != ApplicationConstant.Claims.PurposeTwoFactor)
            {
                return null;
            }
            return Guid.TryParse(principal.FindFirst("sub")?.Value, out var id) ? (id, principal.FindFirst("remember")?.Value == "1") : null;
        }
        catch
        {
            return null;
        }
    }
}
