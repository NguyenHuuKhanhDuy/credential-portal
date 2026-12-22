using Portal.Application.Common.Services;
using System.Globalization;
using System.Text.RegularExpressions;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Users.Commands.InviteUser;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Commands.InviteBatch;

public static class InviteRules
{
    public const int MaxBatch = 20;

    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public static bool IsEmail(string value)
    {
        return value.Length <= 254 && EmailPattern.IsMatch(value);
    }

    /// <summary>Display name taken from the part before @: lan.vo becomes Lan Vo. The person can correct it later.</summary>
    public static string NameFromEmail(string email)
    {
        var local = email.Split('@')[0];
        var words = local.Split(['.', '_', '-', '+'], StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return email;
        }
        return string.Join(' ', words.Select(w => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(w.ToLowerInvariant())));
    }
}

/// <summary>One line per email. Nothing is created unless every line is valid, so the admin can fix the list and resend.</summary>
public record InviteBatchCommand(List<string> Emails, Guid? RoleId, Guid? DepartmentId) : IRequest<BaseResponse<InviteBatchResponse>>;

public class InviteBatchError
{
    public int Line { get; set; }
    public string Email { get; set; } = string.Empty;

    /// <summary>email_invalid, email_duplicate or email_exists.</summary>
    public string Code { get; set; } = string.Empty;

    public string? ExistingName { get; set; }
}

public class InviteBatchResponse
{
    public int Invited { get; set; }
    public List<InviteBatchError> Errors { get; set; } = [];
}

public class InviteBatchValidator : AbstractValidator<InviteBatchCommand>
{
    public InviteBatchValidator()
    {
        RuleFor(x => x.Emails).NotEmpty().WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
        RuleFor(x => x.Emails).Must(e => e.Count <= InviteRules.MaxBatch).WithMessage(ErrorCode.INVITE_TOO_MANY.ToString());
    }
}

public class InviteBatchHandler(IMediator mediator, UserManager<AppUser> users, ILogger<InviteBatchHandler> logger, GrantGuard grant) : IRequestHandler<InviteBatchCommand, BaseResponse<InviteBatchResponse>>
{
    public async Task<BaseResponse<InviteBatchResponse>> Handle(InviteBatchCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<InviteBatchResponse>();
        try
        {
            var result = new InviteBatchResponse();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var clean = new List<string>();
            for (var i = 0; i < request.Emails.Count; i++)
            {
                var email = request.Emails[i].Trim();
                var line = i + 1;
                if (!InviteRules.IsEmail(email))
                {
                    result.Errors.Add(new InviteBatchError { Line = line, Email = email, Code = "email_invalid" });
                    continue;
                }
                if (!seen.Add(email))
                {
                    result.Errors.Add(new InviteBatchError { Line = line, Email = email, Code = "email_duplicate" });
                    continue;
                }
                var existing = await users.FindByEmailAsync(email);
                if (existing is not null)
                {
                    result.Errors.Add(new InviteBatchError { Line = line, Email = email, Code = "email_exists", ExistingName = existing.FullName });
                    continue;
                }
                clean.Add(email);
            }

            if (result.Errors.Count > 0)
            {
                response.Ok(result);
                return response;
            }

            var roleIds = request.RoleId is { } roleId ? new List<Guid> { roleId } : new List<Guid>();
            if (!await grant.CanGrantRolesAsync(roleIds, ct))
            {
                response.Forbidden(ErrorCode.PRIVILEGE_ESCALATION);
                return response;
            }

            foreach (var email in clean)
            {
                var invited = await mediator.Send(new InviteUserCommand(email, InviteRules.NameFromEmail(email), request.DepartmentId, roleIds), ct);
                if (!invited.Success)
                {
                    response.BadRequest(Enum.TryParse<ErrorCode>(invited.ErrorMessageCode, out var code) ? code : ErrorCode.EXH_ERR_001);
                    return response;
                }
                result.Invited += 1;
            }
            response.Ok(result);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "InviteBatchHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
