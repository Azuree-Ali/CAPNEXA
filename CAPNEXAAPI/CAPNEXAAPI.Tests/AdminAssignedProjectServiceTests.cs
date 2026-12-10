using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class AdminAssignedProjectServiceTests
{
    [Fact]
    public async Task GetAssignedProjects_ReturnsOnlyApprovedWithSupervisor()
    {
        await using var fixture = await AdminSupervisorAssignmentFixture.CreateAsync();
        var supervisor = await fixture.CreateSupervisorAsync("sup-a@example.com", "Sara", "One", 5);
        var leader = await fixture.CreateStudentAsync("leader-a@example.com", "Alex", "Morgan", "S100");
        var member = await fixture.CreateStudentAsync("member-a@example.com", "Robin", "Ellis", "S101");
        var team = await fixture.CreateTeamAsync("Atlas", "A1B2C3D4E5", leader, member);

        var approved = await fixture.CreateProjectAsync(team, "Campus Atlas", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);

        var draftTeam = await fixture.CreateTeamAsync("Draft Team", "DRFT000001");
        var pendingTeam = await fixture.CreateTeamAsync("Pending Team", "PEND000001");
        var rejectedTeam = await fixture.CreateTeamAsync("Rejected Team", "REJ0000001");
        await fixture.CreateProjectAsync(draftTeam, "Draft", ProjectStatuses.Draft, supervisorId: supervisor.Id);
        await fixture.CreateProjectAsync(pendingTeam, "Pending", ProjectStatuses.PendingReview,
            DateTime.UtcNow.AddDays(-1), supervisorId: supervisor.Id);
        await fixture.CreateProjectAsync(rejectedTeam, "Rejected", ProjectStatuses.Rejected,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);

        var result = await fixture.AssignedProjectService.GetAssignedProjectsAsync(new AdminAssignedProjectQueryDto());

        Assert.True(result.Succeeded);
        var item = Assert.Single(result.Value!.Items);
        Assert.Equal(approved.Id, item.ProjectId);
        Assert.Equal("Campus Atlas", item.Title);
        Assert.Equal("Campus Atlas description", item.Description);
        Assert.Equal(approved.ReviewedAt, item.ReviewedAt);
        Assert.Equal(team.Id, item.Team.TeamId);
        Assert.Equal("Atlas", item.Team.Name);
        Assert.Equal("A1B2C3D4E5", item.Team.TeamCode);
        Assert.Equal(5, item.Team.MaxMembers);
        Assert.Equal(2, item.Team.MemberCount);

        Assert.Equal(supervisor.Id, item.Supervisor.SupervisorId);
        Assert.Equal(supervisor.UserId, item.Supervisor.UserId);
        Assert.Equal("Sara", item.Supervisor.FirstName);
        Assert.Equal("One", item.Supervisor.LastName);
        Assert.Equal("sup-a@example.com", item.Supervisor.Email);
        Assert.Equal(5, item.Supervisor.MaxProjects);
    }

    [Fact]
    public async Task GetAssignedProjects_ExcludesApprovedWithoutSupervisor()
    {
        await using var fixture = await AdminSupervisorAssignmentFixture.CreateAsync();
        var supervisor = await fixture.CreateSupervisorAsync("sup-b@example.com", "Sup", "B", 2);
        var teamWith = await fixture.CreateTeamAsync("With", "WITH000001");
        var teamWithout = await fixture.CreateTeamAsync("Without", "NONE000001");
        var withSup = await fixture.CreateProjectAsync(teamWith, "Has Supervisor", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);
        await fixture.CreateProjectAsync(teamWithout, "No Supervisor", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisorId: null);

        var result = await fixture.AssignedProjectService.GetAssignedProjectsAsync(new AdminAssignedProjectQueryDto());

        var item = Assert.Single(result.Value!.Items);
        Assert.Equal(withSup.Id, item.ProjectId);
    }

    [Fact]
    public async Task GetAssignedProjects_Members_MappedAndOrdered()
    {
        await using var fixture = await AdminSupervisorAssignmentFixture.CreateAsync();
        var supervisor = await fixture.CreateSupervisorAsync("sup-c@example.com", "Sup", "C", 3);
        var leader = await fixture.CreateStudentAsync("leader-c@example.com", "Alex", "Morgan", "S200");
        var member2 = await fixture.CreateStudentAsync("member2-c@example.com", "Robin", "Ellis", "S201");
        var member3 = await fixture.CreateStudentAsync("member3-c@example.com", "Casey", "Lee", "S202");
        var team = await fixture.CreateTeamAsync("Team C", "TEAM00000C", leader, member2, member3);

        // Make ordering explicit: leader first, then JoinedAt asc, then UserId.
        var members = await fixture.Db.TeamMembers.Where(m => m.TeamId == team.Id).ToListAsync();
        var leaderRow = members.Single(m => m.IsLeader);
        var others = members.Where(m => !m.IsLeader).OrderBy(m => m.JoinedAt).ToList();
        leaderRow.JoinedAt = DateTime.UtcNow.AddMinutes(-10);
        others[0].JoinedAt = DateTime.UtcNow.AddMinutes(5);
        others[1].JoinedAt = DateTime.UtcNow.AddMinutes(1); // earlier than others[0]
        await fixture.Db.SaveChangesAsync();

        await fixture.CreateProjectAsync(team, "Ordering Project", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);

        var result = await fixture.AssignedProjectService.GetAssignedProjectsAsync(new AdminAssignedProjectQueryDto());
        var item = Assert.Single(result.Value!.Items);

        Assert.Equal(3, item.Team.Members.Count);
        Assert.True(item.Team.Members[0].IsLeader);
        Assert.Equal("Alex Morgan", item.Team.Members[0].FullName);
        Assert.Equal("Team lead", item.Team.Members[0].RoleLabel);
        Assert.Equal(leader.UserId, item.Team.Members[0].UserId);
        Assert.Equal("Alex", item.Team.Members[0].FirstName);
        Assert.Equal("Morgan", item.Team.Members[0].LastName);

        // Non-leaders ordered by JoinedAt asc (member3 has earlier JoinedAt than member2)
        Assert.False(item.Team.Members[1].IsLeader);
        Assert.Equal("Casey Lee", item.Team.Members[1].FullName);
        Assert.Equal("Member", item.Team.Members[1].RoleLabel);
        Assert.Equal(member3.UserId, item.Team.Members[1].UserId);

        Assert.False(item.Team.Members[2].IsLeader);
        Assert.Equal("Robin Ellis", item.Team.Members[2].FullName);
        Assert.Equal("Member", item.Team.Members[2].RoleLabel);
        Assert.Equal(member2.UserId, item.Team.Members[2].UserId);

        // No extra member fields
        var memberType = typeof(CAPNEXAAPI.DTOs.Response.AdminAssignedProjectMemberDto);
        var names = memberType.GetProperties().Select(p => p.Name).OrderBy(n => n).ToArray();
        Assert.Equal(new[] { "FirstName", "FullName", "IsLeader", "LastName", "RoleLabel", "UserId" }, names);
    }

    [Fact]
    public async Task GetAssignedProjects_SupervisorCountsAndCapacity()
    {
        await using var fixture = await AdminSupervisorAssignmentFixture.CreateAsync();
        var supervisor = await fixture.CreateSupervisorAsync("sup-d@example.com", "Layla", "Nasser", 2);
        var t1 = await fixture.CreateTeamAsync("T1", "T100000001");
        var t2 = await fixture.CreateTeamAsync("T2", "T200000001");
        var t3 = await fixture.CreateTeamAsync("T3", "T300000001");
        await fixture.CreateProjectAsync(t1, "P1", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-3), DateTime.UtcNow.AddDays(-3), supervisor.Id);
        await fixture.CreateProjectAsync(t2, "P2", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-2), supervisor.Id);
        await fixture.CreateProjectAsync(t3, "P3-unrelated", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(-1), null); // unassigned, not counted

        var result = await fixture.AssignedProjectService.GetAssignedProjectsAsync(new AdminAssignedProjectQueryDto());

        Assert.Equal(2, result.Value!.TotalCount);
        Assert.All(result.Value.Items, item =>
        {
            Assert.Equal(2, item.Supervisor.AssignedProjectsCount);
            Assert.Equal(0, item.Supervisor.AvailableCapacity);
            Assert.Equal(2, item.Supervisor.MaxProjects);
        });
    }

    [Fact]
    public async Task GetAssignedProjects_FiltersByTitleCaseInsensitive()
    {
        await using var fixture = await AdminSupervisorAssignmentFixture.CreateAsync();
        var supervisor = await fixture.CreateSupervisorAsync("sup-e@example.com", "Sup", "E", 5);
        var t1 = await fixture.CreateTeamAsync("T1", "CODE0000E1");
        var t2 = await fixture.CreateTeamAsync("T2", "CODE0000E2");
        await fixture.CreateProjectAsync(t1, "Campus Atlas", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);
        await fixture.CreateProjectAsync(t2, "Other Project", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);

        var result = await fixture.AssignedProjectService.GetAssignedProjectsAsync(
            new AdminAssignedProjectQueryDto { Title = "  campus ATLAS  " });

        var item = Assert.Single(result.Value!.Items);
        Assert.Equal("Campus Atlas", item.Title);
    }

    [Fact]
    public async Task GetAssignedProjects_FiltersByTeamCode()
    {
        await using var fixture = await AdminSupervisorAssignmentFixture.CreateAsync();
        var supervisor = await fixture.CreateSupervisorAsync("sup-f@example.com", "Sup", "F", 5);
        var t1 = await fixture.CreateTeamAsync("T1", "A1B2C3D4E5");
        var t2 = await fixture.CreateTeamAsync("T2", "ZZZZ999999");
        await fixture.CreateProjectAsync(t1, "P1", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);
        await fixture.CreateProjectAsync(t2, "P2", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);

        var result = await fixture.AssignedProjectService.GetAssignedProjectsAsync(
            new AdminAssignedProjectQueryDto { TeamCode = "b2c3" });

        var item = Assert.Single(result.Value!.Items);
        Assert.Equal("A1B2C3D4E5", item.Team.TeamCode);
    }

    [Fact]
    public async Task GetAssignedProjects_TitleAndTeamCode_AndMismatch()
    {
        await using var fixture = await AdminSupervisorAssignmentFixture.CreateAsync();
        var supervisor = await fixture.CreateSupervisorAsync("sup-g@example.com", "Sup", "G", 5);
        var t1 = await fixture.CreateTeamAsync("T1", "MATCH00001");
        var t2 = await fixture.CreateTeamAsync("T2", "OTHER00001");
        await fixture.CreateProjectAsync(t1, "Campus Atlas", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);
        await fixture.CreateProjectAsync(t2, "Campus Atlas", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);

        var match = await fixture.AssignedProjectService.GetAssignedProjectsAsync(
            new AdminAssignedProjectQueryDto { Title = "campus", TeamCode = "MATCH" });
        var mismatch = await fixture.AssignedProjectService.GetAssignedProjectsAsync(
            new AdminAssignedProjectQueryDto { Title = "campus", TeamCode = "NOMATCH" });

        Assert.Equal("MATCH00001", Assert.Single(match.Value!.Items).Team.TeamCode);
        Assert.Empty(mismatch.Value!.Items);
        Assert.Equal(0, mismatch.Value.TotalCount);
    }

    [Fact]
    public async Task GetAssignedProjects_LikeWildcardsAreEscaped()
    {
        await using var fixture = await AdminSupervisorAssignmentFixture.CreateAsync();
        var supervisor = await fixture.CreateSupervisorAsync("sup-h@example.com", "Sup", "H", 5);
        var t1 = await fixture.CreateTeamAsync("T1", "AB_CD00001");
        var t2 = await fixture.CreateTeamAsync("T2", "ABXCD00001");
        await fixture.CreateProjectAsync(t1, "100% Done", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);
        await fixture.CreateProjectAsync(t2, "100X Done", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);

        var byTitle = await fixture.AssignedProjectService.GetAssignedProjectsAsync(
            new AdminAssignedProjectQueryDto { Title = "100%" });
        var byCode = await fixture.AssignedProjectService.GetAssignedProjectsAsync(
            new AdminAssignedProjectQueryDto { TeamCode = "AB_CD" });

        Assert.Equal("100% Done", Assert.Single(byTitle.Value!.Items).Title);
        Assert.Equal("AB_CD00001", Assert.Single(byCode.Value!.Items).Team.TeamCode);
    }

    [Fact]
    public async Task GetAssignedProjects_PaginationAndInvalidPagination()
    {
        await using var fixture = await AdminSupervisorAssignmentFixture.CreateAsync();
        var supervisor = await fixture.CreateSupervisorAsync("sup-i@example.com", "Sup", "I", 10);
        for (var i = 1; i <= 3; i++)
        {
            var team = await fixture.CreateTeamAsync($"T{i}", $"PAGE00000{i}");
            await fixture.CreateProjectAsync(team, $"P{i}", ProjectStatuses.Approved,
                DateTime.UtcNow.AddDays(-10 + i), DateTime.UtcNow.AddDays(-10 + i), supervisor.Id);
        }

        var page1 = await fixture.AssignedProjectService.GetAssignedProjectsAsync(new AdminAssignedProjectQueryDto { Page = 1, PageSize = 2 });
        var page2 = await fixture.AssignedProjectService.GetAssignedProjectsAsync(new AdminAssignedProjectQueryDto { Page = 2, PageSize = 2 });

        Assert.Equal(2, page1.Value!.Items.Count);
        Assert.Equal(3, page1.Value.TotalCount);
        Assert.Equal(2, page1.Value.TotalPages);
        var p2 = Assert.Single(page2.Value!.Items);
        Assert.Equal(3, page2.Value.TotalCount);
        Assert.Equal(2, page2.Value.TotalPages);
        Assert.DoesNotContain(p2.ProjectId, page1.Value.Items.Select(x => x.ProjectId));

        var badPage = await fixture.AssignedProjectService.GetAssignedProjectsAsync(new AdminAssignedProjectQueryDto { Page = 0 });
        var badSize0 = await fixture.AssignedProjectService.GetAssignedProjectsAsync(new AdminAssignedProjectQueryDto { PageSize = 0 });
        var badSize101 = await fixture.AssignedProjectService.GetAssignedProjectsAsync(new AdminAssignedProjectQueryDto { PageSize = 101 });
        Assert.Equal("invalid_pagination", badPage.ErrorCode);
        Assert.Equal("invalid_pagination", badSize0.ErrorCode);
        Assert.Equal("invalid_pagination", badSize101.ErrorCode);
        Assert.Equal(AdminAssignedProjectError.InvalidRequest, badSize101.Error);
    }

    [Fact]
    public async Task GetAssignedProjects_OrdersByReviewedAtDescThenProjectId()
    {
        await using var fixture = await AdminSupervisorAssignmentFixture.CreateAsync();
        var supervisor = await fixture.CreateSupervisorAsync("sup-j@example.com", "Sup", "J", 10);
        var t1 = await fixture.CreateTeamAsync("T1", "ORD0000001");
        var t2 = await fixture.CreateTeamAsync("T2", "ORD0000002");
        var t3 = await fixture.CreateTeamAsync("T3", "ORD0000003");
        var older = await fixture.CreateProjectAsync(t1, "Older", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-5), DateTime.UtcNow.AddDays(-4), supervisor.Id);
        var newer = await fixture.CreateProjectAsync(t2, "Newer", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);
        var sameTimeFirst = await fixture.CreateProjectAsync(t3, "SameTime1", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-3), DateTime.UtcNow.AddDays(-2), supervisor.Id);
        // Force same ReviewedAt for t3 and another to test ProjectId tie (create 4th)
        var t4 = await fixture.CreateTeamAsync("T4", "ORD0000004");
        var sameTimeSecond = await fixture.CreateProjectAsync(t4, "SameTime2", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-3), sameTimeFirst.ReviewedAt, supervisor.Id);

        var result = await fixture.AssignedProjectService.GetAssignedProjectsAsync(new AdminAssignedProjectQueryDto());

        Assert.Equal(
            new[] { newer.Id, Math.Min(sameTimeFirst.Id, sameTimeSecond.Id), Math.Max(sameTimeFirst.Id, sameTimeSecond.Id), older.Id },
            result.Value!.Items.Select(i => i.ProjectId).ToArray());
    }

    [Fact]
    public async Task GetAssignedProjects_InactiveSupervisorStillAppears()
    {
        await using var fixture = await AdminSupervisorAssignmentFixture.CreateAsync();
        var supervisor = await fixture.CreateSupervisorAsync("sup-k@example.com", "Ina", "Ctive", 2, isActive: false);
        var team = await fixture.CreateTeamAsync("Inactive Sup Team", "INACT00001");
        await fixture.CreateProjectAsync(team, "Inactive Sup Project", ProjectStatuses.Approved,
            DateTime.UtcNow.AddDays(-2), DateTime.UtcNow.AddDays(-1), supervisor.Id);

        var result = await fixture.AssignedProjectService.GetAssignedProjectsAsync(new AdminAssignedProjectQueryDto());

        var item = Assert.Single(result.Value!.Items);
        Assert.Equal(supervisor.Id, item.Supervisor.SupervisorId);
        Assert.Equal("Ina", item.Supervisor.FirstName);
    }
}
