using System.Security.Claims;
using CAPNEXAAPI.Areas.Student.Controllers;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class TeamsControllerTests
{
    [Fact]
    public async Task Mutations_PassStudentClaimAndRequestsToService()
    {
        var service = new FakeTeamService();
        var controller = Controller(service);
        controller.HttpContext.User = Principal(new Claim(ClaimTypes.NameIdentifier, "student-actor"));

        await controller.Create(new CreateTeamDto { Name = "Team One" });
        await controller.Join(new JoinTeamDto { TeamCode = "secret-code" });
        await controller.Leave();

        Assert.Equal("student-actor", service.LastCreateUserId);
        Assert.Equal("Team One", service.LastCreateName);
        Assert.Equal("student-actor", service.LastJoinUserId);
        Assert.Equal("secret-code", service.LastJoinTeamCode);
        Assert.Equal("student-actor", service.LastLeaveUserId);
    }

    [Fact]
    public async Task Create_UsesSubClaimWhenNameIdentifierIsMissing()
    {
        var service = new FakeTeamService();
        var controller = Controller(service);
        controller.HttpContext.User = Principal(new Claim("sub", "student-sub-actor"));

        await controller.Create(new CreateTeamDto { Name = "Team Two" });

        Assert.Equal("student-sub-actor", service.LastCreateUserId);
    }

    private static ClaimsPrincipal Principal(Claim claim)
        => new(new ClaimsIdentity([claim], "Test"));

    private static TeamsController Controller(FakeTeamService service)
    {
        var controller = new TeamsController(service);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        return controller;
    }

    private sealed class FakeTeamService : ITeamService
    {
        public string? LastCreateUserId { get; private set; }
        public string? LastCreateName { get; private set; }
        public string? LastJoinUserId { get; private set; }
        public string? LastJoinTeamCode { get; private set; }
        public string? LastLeaveUserId { get; private set; }

        public Task<TeamResult<TeamDto>> CreateAsync(string userId, string name)
        {
            LastCreateUserId = userId;
            LastCreateName = name;
            return Task.FromResult(new TeamResult<TeamDto>(new TeamDto()));
        }

        public Task<TeamResult<TeamDto>> GetMineAsync(string userId)
            => throw new NotSupportedException();

        public Task<TeamResult<TeamDto>> JoinAsync(string userId, string teamCode)
        {
            LastJoinUserId = userId;
            LastJoinTeamCode = teamCode;
            return Task.FromResult(new TeamResult<TeamDto>(new TeamDto()));
        }

        public Task<TeamResult<bool>> LeaveAsync(string userId)
        {
            LastLeaveUserId = userId;
            return Task.FromResult(new TeamResult<bool>(true));
        }
    }
}
