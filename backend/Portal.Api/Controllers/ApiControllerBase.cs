using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Portal.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase(IMediator mediator) : ControllerBase
{
    protected IMediator Mediator => mediator;
}

public static class ControllerFileExtensions
{
    public static IActionResult ToCsv(this ControllerBase c, Portal.Application.Features.Users.Queries.ExportUsers.CsvFile f)
    {
        return c.File(f.Content, "text/csv; charset=utf-8", f.FileName);
    }
}
