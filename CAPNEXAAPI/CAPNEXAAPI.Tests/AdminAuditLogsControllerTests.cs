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

public sealed class AdminAuditLogsControllerTests
{
    [Fact]
    public void Controller_RequiresAdminAreaRoleAndExpectedRoutes()
    {
        var type = typeof(AuditLogsController);

        var area = Assert.Single(type.GetCustomAttributes<AreaAttribute>());
        Assert.Equal(CD.ADMIN_AREA, area.RouteValue);

        var authorize = Assert.Single(type.GetCustomAttributes<AuthorizeAttribute>());
        Assert.Equal(CD.ADMIN_ROLE, authorize.Roles);
        Assert.Empty(type.GetCustomAttributes<AllowAnonymousAttribute>());

        var route = Assert.Single(type.GetCustomAttributes<RouteAttribute>());
        Assert.Equal("api/[area]/[controller]", route.Template);

        var actions = type.GetMethod(nameof(AuditLogsController.GetActions))!;
        Assert.Equal("actions", actions.GetCustomAttribute<HttpGetAttribute>()!.Template);

        var list = type.GetMethod(nameof(AuditLogsController.GetLogs))!;
        Assert.Null(list.GetCustomAttribute<HttpGetAttribute>()!.Template);

        var detail = type.GetMethod(nameof(AuditLogsController.GetLog))!;
        Assert.Equal("{id:int}", detail.GetCustomAttribute<HttpGetAttribute>()!.Template);

        foreach (var method in type.GetMethods(
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            Assert.Empty(method.GetCustomAttributes(typeof(AllowAnonymousAttribute), false));
        }
    }

    [Fact]
    public async Task GetLogs_ReturnsOkAndDelegatesQuery()
    {
        var value = new AdminAuditLogListDto
        {
            Page = 2,
            PageSize = 10,
            TotalCount = 1,
            TotalPages = 1,
            Items = [new AdminAuditLogItemDto { Id = 3, Action = "TeamCreated" }]
        };
        var service = new FakeAdminAuditLogService
        {
            ListResult = new AdminAuditLogResult<AdminAuditLogListDto>(value)
        };
        var controller = Controller(service);
        var query = new AdminAuditLogQueryDto { Page = 2, PageSize = 10 };

        var result = await controller.GetLogs(query);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(value, ok.Value);
        Assert.Same(query, service.LastQuery);
    }

    [Fact]
    public async Task GetLogs_InvalidPagination_ReturnsBadRequest()
    {
        var service = new FakeAdminAuditLogService
        {
            ListResult = new AdminAuditLogResult<AdminAuditLogListDto>(
                default, AdminAuditLogError.InvalidRequest, "invalid_pagination")
        };
        var controller = Controller(service);

        var result = await controller.GetLogs(new AdminAuditLogQueryDto { Page = 0 });

        Assert.Equal(400, Assert.IsAssignableFrom<ObjectResult>(result).StatusCode);
        Assert.Contains("invalid_pagination", BodyOf(result));
    }

    [Fact]
    public async Task GetLogs_InvalidAction_ReturnsBadRequest()
    {
        var service = new FakeAdminAuditLogService
        {
            ListResult = new AdminAuditLogResult<AdminAuditLogListDto>(
                default, AdminAuditLogError.InvalidRequest, "invalid_action_filter")
        };
        var controller = Controller(service);

        var result = await controller.GetLogs(new AdminAuditLogQueryDto { Action = "Unknown" });

        Assert.Equal(400, Assert.IsAssignableFrom<ObjectResult>(result).StatusCode);
        Assert.Contains("invalid_action_filter", BodyOf(result));
    }

    [Fact]
    public async Task GetLogs_InvalidDateRange_ReturnsBadRequest()
    {
        var service = new FakeAdminAuditLogService
        {
            ListResult = new AdminAuditLogResult<AdminAuditLogListDto>(
                default, AdminAuditLogError.InvalidRequest, "invalid_date_range")
        };
        var controller = Controller(service);

        var result = await controller.GetLogs(new AdminAuditLogQueryDto());

        Assert.Equal(400, Assert.IsAssignableFrom<ObjectResult>(result).StatusCode);
        Assert.Contains("invalid_date_range", BodyOf(result));
    }

    [Fact]
    public async Task GetLog_ReturnsOkAndDelegatesId()
    {
        var value = new AdminAuditLogItemDto { Id = 4, Action = "EmailChanged" };
        var service = new FakeAdminAuditLogService
        {
            DetailResult = new AdminAuditLogResult<AdminAuditLogItemDto>(value)
        };
        var controller = Controller(service);

        var result = await controller.GetLog(4);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(value, ok.Value);
        Assert.Equal(4, service.LastDetailId);
    }

    [Fact]
    public async Task GetLog_Missing_ReturnsNotFound()
    {
        var service = new FakeAdminAuditLogService
        {
            DetailResult = new AdminAuditLogResult<AdminAuditLogItemDto>(
                default, AdminAuditLogError.NotFound, "audit_log_not_found")
        };
        var controller = Controller(service);

        var result = await controller.GetLog(4);

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Contains("audit_log_not_found", BodyOf(result));
        Assert.Contains("The audit log entry was not found.", BodyOf(result));
    }

    [Fact]
    public async Task GetActions_ReturnsOk()
    {
        var value = new AdminAuditLogActionsDto
        {
            Actions = [new AdminAuditLogActionDto { Action = "TeamCreated", Group = "TeamsAndProposals" }]
        };
        var service = new FakeAdminAuditLogService
        {
            ActionsResult = new AdminAuditLogResult<AdminAuditLogActionsDto>(value)
        };
        var controller = Controller(service);

        var result = await controller.GetActions();

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(value, ok.Value);
    }

    [Fact]
    public async Task OperationFailure_ReturnsServerError()
    {
        var service = new FakeAdminAuditLogService
        {
            ListResult = new AdminAuditLogResult<AdminAuditLogListDto>(
                default, AdminAuditLogError.OperationFailed, "admin_audit_log_operation_failed")
        };
        var controller = Controller(service);

        var result = await controller.GetLogs(new AdminAuditLogQueryDto());

        Assert.Equal(500, Assert.IsAssignableFrom<ObjectResult>(result).StatusCode);
        Assert.Contains("admin_audit_log_operation_failed", BodyOf(result));
    }

    [Fact]
    public async Task SuccessfulResponses_DoNotSerializeAnIpField()
    {
        var service = new FakeAdminAuditLogService
        {
            DetailResult = new AdminAuditLogResult<AdminAuditLogItemDto>(
                new AdminAuditLogItemDto { Id = 1, Action = "TeamCreated" })
        };
        var controller = Controller(service);

        var result = await controller.GetLog(1);

        var ok = Assert.IsType<OkObjectResult>(result);
        var json = System.Text.Json.JsonSerializer.Serialize(ok.Value);
        Assert.DoesNotContain("ipAddress", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("clientIp", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("remoteIpAddress", json, StringComparison.OrdinalIgnoreCase);
    }

    private static AuditLogsController Controller(FakeAdminAuditLogService service)
    {
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "admin-1")], "test"))
        };
        return new AuditLogsController(service)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
    }

    private static string BodyOf(IActionResult result)
        => Assert.IsAssignableFrom<ObjectResult>(result).Value?.ToString() ?? string.Empty;

    private sealed class FakeAdminAuditLogService : IAdminAuditLogService
    {
        public AdminAuditLogResult<AdminAuditLogListDto> ListResult { get; init; }
            = new(new AdminAuditLogListDto());
        public AdminAuditLogResult<AdminAuditLogItemDto> DetailResult { get; init; }
            = new(new AdminAuditLogItemDto());
        public AdminAuditLogResult<AdminAuditLogActionsDto> ActionsResult { get; init; }
            = new(new AdminAuditLogActionsDto());
        public AdminAuditLogQueryDto? LastQuery { get; private set; }
        public int? LastDetailId { get; private set; }

        public Task<AdminAuditLogResult<AdminAuditLogListDto>> GetLogsAsync(
            AdminAuditLogQueryDto query)
        {
            LastQuery = query;
            return Task.FromResult(ListResult);
        }

        public Task<AdminAuditLogResult<AdminAuditLogItemDto>> GetLogAsync(int id)
        {
            LastDetailId = id;
            return Task.FromResult(DetailResult);
        }

        public Task<AdminAuditLogResult<AdminAuditLogActionsDto>> GetActionsAsync()
            => Task.FromResult(ActionsResult);
    }
}
