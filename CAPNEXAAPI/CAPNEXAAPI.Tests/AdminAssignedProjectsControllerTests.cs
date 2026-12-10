using System.Reflection;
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

public sealed class AdminAssignedProjectsControllerTests
{
    [Fact]
    public void Controller_RequiresAdminAreaRoleAndRoute()
    {
        var type = typeof(AssignedProjectsController);

        var area = Assert.Single(type.GetCustomAttributes<AreaAttribute>());
        Assert.Equal(CD.ADMIN_AREA, area.RouteValue);

        var authorize = Assert.Single(type.GetCustomAttributes<AuthorizeAttribute>());
        Assert.Equal(CD.ADMIN_ROLE, authorize.Roles);
        Assert.DoesNotContain(CD.SUPERVISOR_ROLE, authorize.Roles ?? string.Empty);
        Assert.Empty(type.GetCustomAttributes<AllowAnonymousAttribute>());

        var route = Assert.Single(type.GetCustomAttributes<RouteAttribute>());
        Assert.Equal("api/[area]/[controller]", route.Template);

        var get = type.GetMethod(nameof(AssignedProjectsController.GetAssignedProjects))!;
        Assert.NotNull(get.GetCustomAttribute<HttpGetAttribute>());
    }

    [Fact]
    public async Task GetAssignedProjects_ReturnsOkAndDelegatesQuery()
    {
        var value = new AdminAssignedProjectListDto
        {
            Page = 2,
            PageSize = 5,
            TotalCount = 1,
            TotalPages = 1,
            Items = [new AdminAssignedProjectListItemDto { ProjectId = 9 }]
        };
        var service = new FakeAdminAssignedProjectService
        {
            Result = new AdminAssignedProjectResult<AdminAssignedProjectListDto>(value)
        };
        var controller = new AssignedProjectsController(service);
        var query = new AdminAssignedProjectQueryDto { Title = "t", TeamCode = "c", Page = 2, PageSize = 5 };

        var result = await controller.GetAssignedProjects(query);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(value, ok.Value);
        Assert.Same(query, service.LastQuery);
    }

    [Fact]
    public async Task GetAssignedProjects_InvalidPagination_ReturnsBadRequest()
    {
        var service = new FakeAdminAssignedProjectService
        {
            Result = new AdminAssignedProjectResult<AdminAssignedProjectListDto>(
                default, AdminAssignedProjectError.InvalidRequest, "invalid_pagination")
        };
        var controller = new AssignedProjectsController(service);

        var result = await controller.GetAssignedProjects(new AdminAssignedProjectQueryDto { Page = 0 });

        var bad = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Contains("invalid_pagination", bad.Value?.ToString());
        Assert.Contains("Page must be at least 1 and pageSize must be between 1 and 100.", bad.Value?.ToString());
    }

    [Fact]
    public async Task GetAssignedProjects_OperationFailure_ReturnsServerError()
    {
        var service = new FakeAdminAssignedProjectService
        {
            Result = new AdminAssignedProjectResult<AdminAssignedProjectListDto>(
                default, AdminAssignedProjectError.OperationFailed, "admin_assigned_project_operation_failed")
        };
        var controller = new AssignedProjectsController(service);

        var result = await controller.GetAssignedProjects(new AdminAssignedProjectQueryDto());

        var err = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, err.StatusCode);
        Assert.Contains("admin_assigned_project_operation_failed", err.Value?.ToString());
    }

    private sealed class FakeAdminAssignedProjectService : IAdminAssignedProjectService
    {
        public AdminAssignedProjectResult<AdminAssignedProjectListDto> Result { get; init; }
            = new(new AdminAssignedProjectListDto());
        public AdminAssignedProjectQueryDto? LastQuery { get; private set; }

        public Task<AdminAssignedProjectResult<AdminAssignedProjectListDto>> GetAssignedProjectsAsync(
            AdminAssignedProjectQueryDto query)
        {
            LastQuery = query;
            return Task.FromResult(Result);
        }
    }
}
