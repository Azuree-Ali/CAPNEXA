using System.Net;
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
    public async Task Mutations_PassStudentClaimAndClientIpToService()
    {
        var service = new FakeTeamService();
        var controller = Controller(service);
        controller.HttpContext.User = Principal(new Claim(ClaimTypes.NameIdentifier, "student-actor"));
        controller.HttpContext.Connection.RemoteIpAddress = IPAddress.Parse("10.2.3.4");

        await controller.Create(new CreateTeamDto { Name = "Team One" });
        await controller.Join(new JoinTeamDto { TeamCode = "secret-code" });
        await controller.Leave();

        Assert.Equal("student-actor", service.LastCreateUserId);
        Assert.Equal("Team One", service.LastCreateName);
        Assert.Equal("10.2.3.4", service.LastCreateIp);
        Assert.Equal("student-actor", service.LastJoinUserId);
        Assert.Equal("secret-code", service.LastJoinTeamCode);
        Assert.Equal("10.2.3.4", service.LastJoinIp);
        Assert.Equal("student-actor", service.LastLeaveUserId);
        Assert.Equal("10.2.3.4", service.LastLeaveIp);
    }

    [Fact]
    public async Task Create_UsesSubClaimWhenNameIdentifierIsMissing()
    {
        var service = new FakeTeamService();
        var controller = Controller(service);
        controller.HttpContext.User = Principal(new Claim("sub", "student-sub-actor"));

        await controller.Create(new CreateTeamDto { Name = "Team Two" });

        Assert.Equal("student-sub-actor", service.LastCreateUserId);
        Assert.Null(service.LastCreateIp);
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
        public string? LastCreateIp { get; private set; }
        public string? LastJoinUserId { get; private set; }
        public string? LastJoinTeamCode { get; private set; }
        public string? LastJoinIp { get; private set; }
        public string? LastLeaveUserId { get; private set; }
        public string? LastLeaveIp { get; private set; }

        public Task<TeamResult<TeamDto>> CreateAsync(string userId, string name, string? ipAddress)
        {
            LastCreateUserId = userId;
            LastCreateName = name;
            LastCreateIp = ipAddress;
            return Task.FromResult(new TeamResult<TeamDto>(new TeamDto()));
        }

        public Task<TeamResult<TeamDto>> GetMineAsync(string userId)
            => throw new NotSupportedException();

        public Task<TeamResult<TeamDto>> JoinAsync(string userId, string teamCode, string? ipAddress)
        {
            LastJoinUserId = userId;
            LastJoinTeamCode = teamCode;
            LastJoinIp = ipAddress;
            return Task.FromResult(new TeamResult<TeamDto>(new TeamDto()));
        }

        public Task<TeamResult<bool>> LeaveAsync(string userId, string? ipAddress)
        {
            LastLeaveUserId = userId;
            LastLeaveIp = ipAddress;
            return Task.FromResult(new TeamResult<bool>(true));
        }
    }
}
