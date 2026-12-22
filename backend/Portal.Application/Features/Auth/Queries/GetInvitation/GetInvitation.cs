using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Queries.GetInvitation;

public record GetInvitationQuery(string Token) : IRequest<BaseResponse<InvitationInfoResponse>>;

public class InvitationInfoResponse
{
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    /// <summary>"valid" or "expired". Used or replaced links are reported as invalid instead.</summary>
    public string Status { get; set; } = "valid";
    public int ValidDays { get; set; }
}

public class GetInvitationHandler(IUnitOfWork uow, IInvitationTokenService tokens, ILogger<GetInvitationHandler> logger, TimeProvider time)
    : IRequestHandler<GetInvitationQuery, BaseResponse<InvitationInfoResponse>>
{
    public async Task<BaseResponse<InvitationInfoResponse>> Handle(GetInvitationQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<InvitationInfoResponse>();
        try
        {
            var hash = tokens.Hash(request.Token);
            var inv = await uow.Invitation.GetAll().FirstOrDefaultAsync(i => i.TokenHash == hash, ct);
            if (inv is null || inv.UsedAt != null || inv.SupersededAt != null)
            {
                response.BadRequest(ErrorCode.INVITATION_INVALID);
                return response;
            }
            var user = await uow.User.GetAll().AsNoTracking().FirstOrDefaultAsync(u => u.Id == inv.UserId, ct);
            if (user is null)
            {
                response.BadRequest(ErrorCode.INVITATION_INVALID);
                return response;
            }
            var expired = inv.ExpiresAt <= time.GetUtcNow().UtcDateTime;
            response.Ok(new InvitationInfoResponse
            {
                Email = user.Email!,
                FullName = user.FullName,
                ExpiresAt = inv.ExpiresAt,
                Status = expired ? "expired" : "valid",
                ValidDays = (int)Math.Round((inv.ExpiresAt - inv.CreatedAt).TotalDays)
            });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetInvitationHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
