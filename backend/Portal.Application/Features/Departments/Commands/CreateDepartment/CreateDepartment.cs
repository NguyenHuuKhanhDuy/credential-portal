using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Departments.Commands.CreateDepartment;

public record CreateDepartmentCommand(string Name, string Code, string? Description, Guid? ParentId) : IRequest<BaseResponse<CreateDepartmentResponse>>;

public class CreateDepartmentResponse
{
    public Guid Id { get; set; }
}

public class CreateDepartmentValidator : AbstractValidator<CreateDepartmentCommand>
{
    public CreateDepartmentValidator()
    {
        RuleFor(x => x.Name).RequiredField().MaximumLength(100).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
        RuleFor(x => x.Code).CodeField();
        RuleFor(x => x.Description).MaximumLength(500).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
    }
}

public class CreateDepartmentHandler(IUnitOfWork uow, ILogger<CreateDepartmentHandler> logger) : IRequestHandler<CreateDepartmentCommand, BaseResponse<CreateDepartmentResponse>>
{
    public async Task<BaseResponse<CreateDepartmentResponse>> Handle(CreateDepartmentCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<CreateDepartmentResponse>();
        try
        {
            var name = request.Name.Trim();
            var code = DepartmentRules.NormalizeCode(request.Code);

            Department? parent = null;
            if (request.ParentId is { } parentId)
            {
                parent = await uow.Department.GetAll().AsNoTracking().FirstOrDefaultAsync(d => d.Id == parentId, ct);
                if (parent is null)
                {
                    response.BadRequest(ErrorCode.DEPARTMENT_NOT_FOUND);
                    return response;
                }
                if (DepartmentRules.Depth(parent.Path) >= DepartmentRules.MaxDepth)
                {
                    response.BadRequest(ErrorCode.DEPARTMENT_TOO_DEEP);
                    return response;
                }
            }

            if (await uow.Department.GetAll().AnyAsync(d => d.Name.ToLower() == name.ToLower(), ct))
            {
                response.Conflict(ErrorCode.DEPARTMENT_NAME_EXISTS);
                return response;
            }
            if (await uow.Department.GetAll().AnyAsync(d => d.Code == code, ct))
            {
                response.Conflict(ErrorCode.DEPARTMENT_CODE_EXISTS);
                return response;
            }

            var department = new Department
            {
                Id = Guid.NewGuid(),
                Name = name,
                Code = code,
                Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                ParentId = parent?.Id,
                Path = DepartmentRules.BuildPath(parent?.Path, code),
            };
            uow.Department.Add(department);
            await uow.SaveChangesAsync(ct);
            response.Ok(new CreateDepartmentResponse { Id = department.Id });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "CreateDepartmentHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
