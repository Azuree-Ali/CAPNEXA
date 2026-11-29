using System.Security.Claims;
using CAPNEXAAPI.Areas.Student.Controllers;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class ProjectProposalsControllerTests
{
    [Fact]
    public async Task Mutations_PassStudentClaimAndRequestsToService()
    {
        var service = new FakeProjectProposalService();
        var controller = Controller(service);
        controller.HttpContext.User = Principal(new Claim(ClaimTypes.NameIdentifier, "student-actor"));
        var request = new CreateProjectProposalDto
        {
            Title = "Request Title",
            Description = "Request description from body."
        };

        await controller.Create(request);
        await controller.Update(7, request);
        await controller.Submit(7);

        Assert.Equal("student-actor", service.LastCreateUserId);
        Assert.Same(request, service.LastCreateRequest);
        Assert.Equal("student-actor", service.LastUpdateUserId);
        Assert.Equal(7, service.LastUpdateProjectId);
        Assert.Same(request, service.LastUpdateRequest);
        Assert.Equal("student-actor", service.LastSubmitUserId);
        Assert.Equal(7, service.LastSubmitProjectId);
    }

    [Fact]
    public async Task Create_UsesSubClaimWhenNameIdentifierIsMissing()
    {
        var service = new FakeProjectProposalService();
        var controller = Controller(service);
        controller.HttpContext.User = Principal(new Claim("sub", "student-sub-actor"));

        await controller.Create(new CreateProjectProposalDto
        {
            Title = "Title",
            Description = "Description text."
        });

        Assert.Equal("student-sub-actor", service.LastCreateUserId);
    }

    private static ClaimsPrincipal Principal(Claim claim)
        => new(new ClaimsIdentity([claim], "Test"));

    private static ProjectProposalsController Controller(FakeProjectProposalService service)
    {
        var controller = new ProjectProposalsController(service);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        return controller;
    }

    private sealed class FakeProjectProposalService : IProjectProposalService
    {
        public string? LastCreateUserId { get; private set; }
        public CreateProjectProposalDto? LastCreateRequest { get; private set; }
        public string? LastUpdateUserId { get; private set; }
        public int LastUpdateProjectId { get; private set; }
        public CreateProjectProposalDto? LastUpdateRequest { get; private set; }
        public string? LastSubmitUserId { get; private set; }
        public int LastSubmitProjectId { get; private set; }

        public Task<ProjectProposalResult<IReadOnlyList<ProjectProposalDto>>> GetMineAsync(string userId)
            => throw new NotSupportedException();

        public Task<ProjectProposalResult<ProjectProposalDto>> CreateAsync(
            string userId,
            CreateProjectProposalDto request)
        {
            LastCreateUserId = userId;
            LastCreateRequest = request;
            return Task.FromResult(new ProjectProposalResult<ProjectProposalDto>(new ProjectProposalDto()));
        }

        public Task<ProjectProposalResult<ProjectProposalDto>> UpdateAsync(
            string userId,
            int projectId,
            CreateProjectProposalDto request)
        {
            LastUpdateUserId = userId;
            LastUpdateProjectId = projectId;
            LastUpdateRequest = request;
            return Task.FromResult(new ProjectProposalResult<ProjectProposalDto>(new ProjectProposalDto()));
        }

        public Task<ProjectProposalResult<ProjectProposalDto>> SubmitAsync(
            string userId,
            int projectId)
        {
            LastSubmitUserId = userId;
            LastSubmitProjectId = projectId;
            return Task.FromResult(new ProjectProposalResult<ProjectProposalDto>(new ProjectProposalDto()));
        }
    }
}
