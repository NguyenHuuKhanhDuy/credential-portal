using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.EmailTemplates.Commands.SendTestEmailTemplate;

/// <summary>Sends the draft on screen, filled with sample data, to the person who asked.</summary>
public record SendTestEmailTemplateCommand(string Key, string Language, EmailTemplateText Text) : IRequest<BaseResponse<SendTestEmailTemplateResponse>>;

public class SendTestEmailTemplateResponse
{
    public string SentTo { get; set; } = string.Empty;
}

public class SendTestEmailTemplateHandler(IUnitOfWork uow, IEmailTemplateRenderer renderer, IEmailSender sender, ICurrentUser current, ILogger<SendTestEmailTemplateHandler> logger) : IRequestHandler<SendTestEmailTemplateCommand, BaseResponse<SendTestEmailTemplateResponse>>
{
    public async Task<BaseResponse<SendTestEmailTemplateResponse>> Handle(SendTestEmailTemplateCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<SendTestEmailTemplateResponse>();
        try
        {
            var definition = EmailTemplateCatalog.Find(request.Key);
            if (definition is null || !EmailTemplateLanguages.IsSupported(request.Language) || current.UserId is not { } userId)
            {
                response.NotFound(ErrorCode.EMAIL_TEMPLATE_NOT_FOUND);
                return response;
            }

            if (renderer.Validate(request.Key, request.Text).Count > 0)
            {
                response.BadRequest(ErrorCode.EMAIL_TEMPLATE_INVALID);
                return response;
            }

            var user = await uow.User.GetAll().AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
            if (user is null || string.IsNullOrEmpty(user.Email))
            {
                response.NotFound(ErrorCode.USER_NOT_FOUND);
                return response;
            }

            var rendered = await renderer.RenderDraftAsync(request.Key, request.Language, request.Text, ct);
            var sent = await sender.SendAsync(new EmailMessage(user.Email, user.FullName, request.Language, definition.Kind, new Dictionary<string, string>(), rendered), ct);
            if (!sent.Success)
            {
                response.InternalServerError(ErrorCode.EXH_ERR_001);
                return response;
            }

            response.Ok(new SendTestEmailTemplateResponse { SentTo = user.Email });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "SendTestEmailTemplateHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }

        return response;
    }
}
