using System.Reflection;
using System.Security.Claims;
using CAPNEXAAPI.Areas.Admin.Controllers;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Services;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class AdminStaffRolesControllerTests
{
    [Fact]
    public void Controller_RequiresAdminAreaRoleAndExpectedRoutes()
    {
        var type = typeof(StaffRolesController);

        var area = Assert.Single(type.GetCustomAttributes<AreaAttribute>());
        Assert.Equal(CD.ADMIN_AREA, area.RouteValue);

        var authorize = Assert.Single(type.GetCustomAttributes<AuthorizeAttribute>());
        Assert.Equal(CD.ADMIN_ROLE, authorize.Roles);
        Assert.Empty(type.GetCustomAttributes<AllowAnonymousAttribute>());

        var route = Assert.Single(type.GetCustomAttributes<RouteAttribute>());
        Assert.Equal("api/[area]/Staff", route.Template);

        var update = type.GetMethod(nameof(StaffRolesController.UpdateRole))!;
        Assert.Equal("{userId}/role", update.GetCustomAttribute<HttpPutAttribute>()!.Template);

        var list = type.GetMethod(nameof(StaffRolesController.GetAdmins))!;
        Assert.Equal("admins", list.GetCustomAttribute<HttpGetAttribute>()!.Template);

        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            Assert.Empty(method.GetCustomAttributes(typeof(AllowAnonymousAttribute), false));
    }

    [Fact]
    public async Task UpdateRole_ReturnsOk_AndPassesAdminUserId()
    {
        var value = new AdminStaffRoleDto { UserId = "u1", Role = CD.ADMIN_ROLE };
        var service = new FakeAdminStaffRoleService { UpdateResult = new AdminStaffRoleResult<AdminStaffRoleDto>(value) };
        var controller = Controller(service, "admin-1");
        var request = new UpdateStaffRoleDto { Role = CD.ADMIN_ROLE };

        var result = await controller.UpdateRole("u1", request);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(value, ok.Value);
        Assert.Equal("admin-1", service.LastAdminUserId);
        Assert.Equal("u1", service.LastTargetUserId);
        Assert.Same(request, service.LastUpdateRequest);
    }

    [Fact]
    public async Task UpdateRole_MapsConflictError()
    {
        var service = new FakeAdminStaffRoleService
        {
            UpdateResult = new AdminStaffRoleResult<AdminStaffRoleDto>(default, AdminStaffRoleError.Conflict, "last_admin_cannot_be_demoted")
        };
        var controller = Controller(service, "admin-1");

        var result = await controller.UpdateRole("u2", new UpdateStaffRoleDto { Role = CD.SUPERVISOR_ROLE });

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        Assert.Contains("last_admin_cannot_be_demoted", BodyOf(conflict));
    }

    [Fact]
    public async Task UpdateRole_MapsSupervisorProfileRequiredAsConflict()
    {
        var service = new FakeAdminStaffRoleService
        {
            UpdateResult = new AdminStaffRoleResult<AdminStaffRoleDto>(default, AdminStaffRoleError.Conflict, "supervisor_profile_required")
        };
        var controller = Controller(service, "admin-1");

        var result = await controller.UpdateRole("u2", new UpdateStaffRoleDto { Role = CD.SUPERVISOR_ROLE });

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        var body = BodyOf(conflict);
        Assert.Contains("supervisor_profile_required", body);
        Assert.Contains("This account has no supervisor profile", body);
    }

    [Fact]
    public async Task GetAdmins_ReturnsOk_AndPassesQuery()
    {
        var value = new AdminStaffAdminListDto { Page = 1, PageSize = 20, TotalCount = 0, TotalPages = 0, Items = [] };
        var service = new FakeAdminStaffRoleService { ListResult = new AdminStaffRoleResult<AdminStaffAdminListDto>(value) };
        var controller = Controller(service, "admin-1");
        var query = new AdminStaffAdminsQueryDto { Search = "a" };

        var result = await controller.GetAdmins(query);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(value, ok.Value);
        Assert.Equal("admin-1", service.LastListAdminUserId);
        Assert.Same(query, service.LastQuery);
    }

    private static StaffRolesController Controller(FakeAdminStaffRoleService service, string? userId)
    {
        var controller = new StaffRolesController(service)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        if (userId is not null)
        {
            controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(
                new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], "test"));
        }
        return controller;
    }

    private static string BodyOf(IActionResult result)
    {
        var value = Assert.IsAssignableFrom<ObjectResult>(result).Value!;
        return string.Join(" ", value.GetType().GetProperties().Select(p => p.GetValue(value)?.ToString() ?? string.Empty));
    }

    private sealed class FakeAdminStaffRoleService : IAdminStaffRoleService
    {
        public AdminStaffRoleResult<AdminStaffRoleDto> UpdateResult { get; set; } = new(new AdminStaffRoleDto());
        public AdminStaffRoleResult<AdminStaffAdminListDto> ListResult { get; set; } = new(new AdminStaffAdminListDto());
        public string? LastAdminUserId { get; private set; }
        public string? LastTargetUserId { get; private set; }
        public UpdateStaffRoleDto? LastUpdateRequest { get; private set; }
        public string? LastListAdminUserId { get; private set; }
        public AdminStaffAdminsQueryDto? LastQuery { get; private set; }

        public Task<AdminStaffRoleResult<AdminStaffRoleDto>> UpdateRoleAsync(string adminUserId, string targetUserId, UpdateStaffRoleDto? request)
        {
            LastAdminUserId = adminUserId;
            LastTargetUserId = targetUserId;
            LastUpdateRequest = request;
            return Task.FromResult(UpdateResult);
        }

        public Task<AdminStaffRoleResult<AdminStaffAdminListDto>> GetAdminsAsync(string adminUserId, AdminStaffAdminsQueryDto query)
        {
            LastListAdminUserId = adminUserId;
            LastQuery = query;
            return Task.FromResult(ListResult);
        }
    }
}
