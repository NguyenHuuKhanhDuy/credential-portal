using System.Reflection;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portal.Api.Authorization;
using Microsoft.AspNetCore.Mvc.Routing;
using Portal.Application.Common.Behaviors;

namespace Portal.UnitTests.Unit;

public class ArchitectureTests
{
    private static readonly Assembly Api = typeof(Program).Assembly;
    private static readonly Assembly Application = typeof(LoggingMaskBehavior<,>).Assembly;

    private static IEnumerable<MethodInfo> Actions() =>
        Api.GetTypes()
            .Where(t => t is { IsAbstract: false, IsPublic: true } && typeof(ControllerBase).IsAssignableFrom(t))
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => m.GetCustomAttributes().Any(a => a is HttpMethodAttribute));

    private static bool IsProtected(MethodInfo action)
    {
        var attributes = action.GetCustomAttributes(true).Concat(action.DeclaringType!.GetCustomAttributes(true)).ToList();
        return attributes.Any(a => a is RequirePermissionAttribute or AuthorizeAttribute or AllowAnonymousAttribute);
    }

    [Fact]
    public void EveryControllerAction_DeclaresItsAccessRule()
    {
        var open = Actions().Where(a => !IsProtected(a)).Select(a => $"{a.DeclaringType!.Name}.{a.Name}").ToList();
        Assert.True(open.Count == 0, "Actions without RequirePermission/Authorize/AllowAnonymous: " + string.Join(", ", open));
    }

    [Fact]
    public void AdminControllers_NeverAllowAnonymous()
    {
        var admin = new[] { "UsersController", "RolesController", "AuditController", "DepartmentsController", "PermissionsController" };
        var leaked = Actions()
            .Where(a => admin.Contains(a.DeclaringType!.Name))
            .Where(a => a.GetCustomAttributes(true).Concat(a.DeclaringType!.GetCustomAttributes(true)).Any(x => x is AllowAnonymousAttribute))
            .Select(a => $"{a.DeclaringType!.Name}.{a.Name}")
            .ToList();
        Assert.Empty(leaked);
    }

    [Fact]
    public void EveryRequestResponse_InheritsBaseResponse()
    {
        var violations = new List<string>();
        foreach (var type in Application.GetTypes().Where(t => t is { IsAbstract: false, IsInterface: false }))
        {
            var request = type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequest<>));
            if (request is null)
            {
                continue;
            }
            var response = request.GetGenericArguments()[0];
            if (!typeof(BaseResponse).IsAssignableFrom(response))
            {
                violations.Add($"{type.Name} -> {response.Name}");
            }
        }
        Assert.True(violations.Count == 0, "Requests whose response is not a BaseResponse: " + string.Join(", ", violations));
    }

    [Fact]
    public void Controllers_AreThin_TheyOnlyDependOnMediatorAndOptions()
    {
        var fat = Api.GetTypes()
            .Where(t => t is { IsAbstract: false, IsPublic: true } && typeof(ControllerBase).IsAssignableFrom(t))
            .SelectMany(t => t.GetConstructors().SelectMany(c => c.GetParameters().Select(p => (Controller: t.Name, p.ParameterType))))
            .Where(x => x.ParameterType != typeof(IMediator) && !x.ParameterType.Name.StartsWith("IOptions", StringComparison.Ordinal))
            .Select(x => $"{x.Controller}({x.ParameterType.Name})")
            .ToList();
        Assert.Empty(fat);
    }
}
