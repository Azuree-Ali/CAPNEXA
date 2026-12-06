using System.Reflection;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Services;
using CAPNEXAAPI.Utils;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class AdminAuditLogServiceTests
{
    [Fact]
    public async Task GetLogs_EmptyTable_ReturnsDefaultPagination()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();

        var result = await fixture.AuditLogService.GetLogsAsync(new AdminAuditLogQueryDto());

        Assert.True(result.Succeeded);
        Assert.Empty(result.Value!.Items);
        Assert.Equal(1, result.Value.Page);
        Assert.Equal(20, result.Value.PageSize);
        Assert.Equal(0, result.Value.TotalCount);
        Assert.Equal(0, result.Value.TotalPages);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetLogs_InvalidPagination_ReturnsInvalidPagination(int page, int pageSize)
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();

        var result = await fixture.AuditLogService.GetLogsAsync(
            new AdminAuditLogQueryDto { Page = page, PageSize = pageSize });

        AssertInvalid(result, "invalid_pagination");
    }

    [Fact]
    public async Task GetLogs_FiltersByActionEntityTypeAndStringEntityId()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();
        var day = Utc(2026, 11, 16);
        var matching = await fixture.CreateLogAsync(null, "TeamCreated", day.AddHours(1), "Team", "ITEM-007");
        await fixture.CreateLogAsync(null, "TeamJoined", day.AddHours(2), "Team", "ITEM-007");
        await fixture.CreateLogAsync(null, "TeamCreated", day.AddHours(3), "Project", "ITEM-007");

        var result = await fixture.AuditLogService.GetLogsAsync(new AdminAuditLogQueryDto
        {
            Action = "  TeamCreated  ",
            EntityType = " Team ",
            EntityId = " ITEM-007 "
        });

        Assert.True(result.Succeeded);
        var item = Assert.Single(result.Value!.Items);
        Assert.Equal(matching.Id, item.Id);
        Assert.Equal("ITEM-007", item.EntityId);
    }

    [Fact]
    public async Task GetLogs_IgnoresBlankStringFilters()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();
        var day = Utc(2026, 11, 16);
        await fixture.CreateLogAsync(null, "TeamCreated", day, "Team", "1");
        await fixture.CreateLogAsync(null, "TeamJoined", day.AddMinutes(1), "Team", "2");

        var result = await fixture.AuditLogService.GetLogsAsync(new AdminAuditLogQueryDto
        {
            Action = "   ",
            EntityType = string.Empty,
            EntityId = "  ",
            UserId = "\t"
        });

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Value!.TotalCount);
    }

    [Fact]
    public async Task GetLogs_FiltersByUserId()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();
        var actor = await fixture.CreateUserAsync("actor@example.edu", "Ada", "Actor");
        var other = await fixture.CreateUserAsync("other@example.edu", "Other", "Actor");
        var day = Utc(2026, 11, 16);
        var matching = await fixture.CreateLogAsync(actor.Id, "PasswordChanged", day);
        await fixture.CreateLogAsync(other.Id, "PasswordChanged", day.AddMinutes(1));

        var result = await fixture.AuditLogService.GetLogsAsync(new AdminAuditLogQueryDto
        {
            UserId = $"  {actor.Id}  "
        });

        Assert.True(result.Succeeded);
        var item = Assert.Single(result.Value!.Items);
        Assert.Equal(matching.Id, item.Id);
        Assert.Equal(actor.Id, item.UserId);
    }

    [Fact]
    public async Task GetLogs_DateRangeInclusiveAndOrdersNewestFirstWithIdTieBreak()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();
        var day = Utc(2026, 11, 16, 10);
        var oldest = await fixture.CreateLogAsync(null, "TeamCreated", day, "Team", "oldest");
        var firstAtBoundary = await fixture.CreateLogAsync(null, "TeamJoined", day.AddHours(1), "Team", "first");
        var secondAtBoundary = await fixture.CreateLogAsync(null, "TeamLeft", day.AddHours(1), "Team", "second");
        await fixture.CreateLogAsync(null, "ProjectProposalCreated", day.AddHours(2), "Project", "outside");

        var result = await fixture.AuditLogService.GetLogsAsync(new AdminAuditLogQueryDto
        {
            From = day,
            To = day.AddHours(1)
        });

        Assert.True(result.Succeeded);
        Assert.Equal(
            [secondAtBoundary.Id, firstAtBoundary.Id, oldest.Id],
            result.Value!.Items.Select(item => item.Id).ToArray());
        Assert.Equal(3, result.Value.TotalCount);
    }

    [Fact]
    public async Task GetLogs_InvalidAction_ReturnsInvalidActionFilter()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();

        var result = await fixture.AuditLogService.GetLogsAsync(
            new AdminAuditLogQueryDto { Action = "UnknownAction" });

        AssertInvalid(result, "invalid_action_filter");
    }

    [Fact]
    public async Task GetLogs_InvalidDateRange_ReturnsInvalidDateRange()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();

        var result = await fixture.AuditLogService.GetLogsAsync(new AdminAuditLogQueryDto
        {
            From = Utc(2026, 11, 17),
            To = Utc(2026, 11, 16)
        });

        AssertInvalid(result, "invalid_date_range");
    }

    [Fact]
    public async Task GetLogs_UnspecifiedFromIsTreatedAsUtc()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();
        var boundary = Utc(2026, 11, 16, 12);
        await fixture.CreateLogAsync(null, "TeamCreated", boundary.AddMinutes(-1));
        var after = await fixture.CreateLogAsync(null, "TeamJoined", boundary.AddMinutes(1));

        var result = await fixture.AuditLogService.GetLogsAsync(new AdminAuditLogQueryDto
        {
            From = DateTime.SpecifyKind(boundary, DateTimeKind.Unspecified)
        });

        Assert.True(result.Succeeded);
        Assert.Equal(after.Id, Assert.Single(result.Value!.Items).Id);
    }

    [Fact]
    public async Task GetLogs_LocalFromIsConvertedToUtc()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();
        var localBoundary = new DateTime(2026, 11, 16, 12, 0, 0, DateTimeKind.Local);
        var utcBoundary = localBoundary.ToUniversalTime();
        await fixture.CreateLogAsync(null, "TeamCreated", utcBoundary.AddMinutes(-1));
        var after = await fixture.CreateLogAsync(null, "TeamJoined", utcBoundary.AddMinutes(1));

        var result = await fixture.AuditLogService.GetLogsAsync(new AdminAuditLogQueryDto
        {
            From = localBoundary
        });

        Assert.True(result.Succeeded);
        Assert.Equal(after.Id, Assert.Single(result.Value!.Items).Id);
    }

    [Fact]
    public async Task GetLogs_DateOnlyToMeansStartOfThatDay()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();
        var startOfDay = Utc(2026, 11, 16);
        var atStart = await fixture.CreateLogAsync(null, "TeamCreated", startOfDay);
        await fixture.CreateLogAsync(null, "TeamJoined", startOfDay.AddSeconds(1));

        var result = await fixture.AuditLogService.GetLogsAsync(new AdminAuditLogQueryDto
        {
            To = new DateTime(2026, 11, 16)
        });

        Assert.True(result.Succeeded);
        Assert.Equal(atStart.Id, Assert.Single(result.Value!.Items).Id);
    }

    [Fact]
    public async Task GetLogs_PaginatesInDatabaseAndCalculatesTotalPages()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();
        var day = Utc(2026, 11, 16, 9);
        for (var minute = 0; minute < 5; minute++)
            await fixture.CreateLogAsync(null, "TeamCreated", day.AddMinutes(minute));

        var result = await fixture.AuditLogService.GetLogsAsync(new AdminAuditLogQueryDto
        {
            Page = 2,
            PageSize = 2
        });

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Value!.Items.Count);
        Assert.Equal(2, result.Value.Page);
        Assert.Equal(2, result.Value.PageSize);
        Assert.Equal(5, result.Value.TotalCount);
        Assert.Equal(3, result.Value.TotalPages);
        Assert.Equal([3, 2], result.Value.Items.Select(item => item.Id).ToArray());
    }

    [Fact]
    public async Task GetLogs_ActorNamePresentAndNullWhenUserIsMissing()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();
        var actor = await fixture.CreateUserAsync("named@example.edu", "Ada", "Lovelace");
        var orphan = await fixture.CreateUserAsync("orphan@example.edu", "Orphan", "User");
        var day = Utc(2026, 11, 16);
        var named = await fixture.CreateLogAsync(actor.Id, "TeamCreated", day);
        var deletedUserLog = await fixture.CreateLogAsync(orphan.Id, "TeamJoined", day.AddMinutes(1));
        var nullUserLog = await fixture.CreateLogAsync(null, "TeamLeft", day.AddMinutes(2));
        fixture.Db.Users.Remove(orphan);
        await fixture.Db.SaveChangesAsync();

        var result = await fixture.AuditLogService.GetLogsAsync(new AdminAuditLogQueryDto());

        Assert.True(result.Succeeded);
        var items = result.Value!.Items.ToDictionary(item => item.Id);
        Assert.Equal("Ada Lovelace", items[named.Id].ActorName);
        Assert.Null(items[deletedUserLog.Id].ActorName);
        Assert.Null(items[nullUserLog.Id].ActorName);
    }

    [Fact]
    public async Task GetLog_FoundAndNotFound()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();
        var log = await fixture.CreateLogAsync(null, "TeamCreated", Utc(2026, 11, 16), "Team", "42", "Team created.");

        var found = await fixture.AuditLogService.GetLogAsync(log.Id);
        var missing = await fixture.AuditLogService.GetLogAsync(int.MaxValue);

        Assert.True(found.Succeeded);
        Assert.Equal(log.Id, found.Value!.Id);
        Assert.Equal("Team created.", found.Value.Description);
        Assert.False(missing.Succeeded);
        Assert.Equal(AdminAuditLogError.NotFound, missing.Error);
        Assert.Equal("audit_log_not_found", missing.ErrorCode);
    }

    [Fact]
    public async Task GetActions_ReturnsTwentyUniqueActionsWithStableGroups()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();

        var result = await fixture.AuditLogService.GetActionsAsync();

        Assert.True(result.Succeeded);
        var actions = result.Value!.Actions;
        Assert.Equal(20, actions.Count);
        Assert.Equal(20, actions.Select(item => item.Action).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(
            "StudentActivated,StudentDeactivated,ProposalApproved,ProposalRejected,SupervisorCapacityUpdated,SupervisorAssigned,SupervisorReassigned,UserPromotedToAdmin,AdminDemotedToSupervisor,StudentProfileUpdated,PasswordChanged,AcademicProfileCompleted,EmailChangeRequested,EmailChanged,TeamCreated,TeamJoined,TeamLeft,ProjectProposalCreated,ProjectProposalUpdated,ProjectProposalSubmitted",
            string.Join(",", actions.Select(item => item.Action)));
        Assert.Equal("Admin", actions[0].Group);
        Assert.Equal("StudentAccount", actions[9].Group);
        Assert.Equal("TeamsAndProposals", actions[14].Group);
        Assert.Equal(
            20,
            AdminAuditLogActions.All.Count(item => AdminAuditLogActions.IsKnown(item.Action)));
    }

    [Fact]
    public void ItemDto_DoesNotExposeIpAddress()
    {
        var properties = typeof(AdminAuditLogItemDto)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name)
            .ToArray();

        Assert.DoesNotContain("IpAddress", properties);
        Assert.DoesNotContain("ClientIp", properties);
        Assert.DoesNotContain("RemoteIpAddress", properties);
    }

    [Fact]
    public async Task GetLogs_IsReadOnly()
    {
        await using var fixture = await AdminAuditLogFixture.CreateAsync();
        await fixture.CreateLogAsync(null, "TeamCreated", Utc(2026, 11, 16));
        var before = await CountLogsAsync(fixture);

        await fixture.AuditLogService.GetLogsAsync(new AdminAuditLogQueryDto());
        await fixture.AuditLogService.GetLogAsync(1);
        await fixture.AuditLogService.GetActionsAsync();

        Assert.Equal(before, await CountLogsAsync(fixture));
    }

    private static async Task<int> CountLogsAsync(AdminAuditLogFixture fixture)
        => await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(fixture.Db.AuditLogs);

    private static DateTime Utc(int year, int month, int day, int hour = 0, int minute = 0, int second = 0)
        => new(year, month, day, hour, minute, second, DateTimeKind.Utc);

    private static void AssertInvalid<T>(
        AdminAuditLogResult<T> result,
        string expectedCode)
    {
        Assert.False(result.Succeeded);
        Assert.Equal(AdminAuditLogError.InvalidRequest, result.Error);
        Assert.Equal(expectedCode, result.ErrorCode);
    }
}
