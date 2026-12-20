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
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CAPNEXAAPI.Tests;

public sealed class AdminProfileControllerTests
{
    [Fact]
    public void Controller_AndEndpoints_HaveExpectedAttributes()
    {
        var type = typeof(ProfileController);
        Assert.Equal(CD.ADMIN_AREA, Assert.Single(type.GetCustomAttributes<AreaAttribute>()).RouteValue);
        Assert.Equal(CD.ADMIN_ROLE, Assert.Single(type.GetCustomAttributes<AuthorizeAttribute>()).Roles);
        Assert.Equal("api/[area]/[controller]", Assert.Single(type.GetCustomAttributes<RouteAttribute>()).Template);

        var confirmGet = type.GetMethod(nameof(ProfileController.ShowEmailChangeConfirmation))!;
        Assert.True(confirmGet.GetCustomAttributes<AllowAnonymousAttribute>().Any());
        var confirmPost = type.GetMethod(nameof(ProfileController.ConfirmEmailChange))!;
        Assert.True(confirmPost.GetCustomAttributes<AllowAnonymousAttribute>().Any());
        Assert.Equal("application/x-www-form-urlencoded", confirmPost.GetCustomAttribute<ConsumesAttribute>()!.ContentTypes.Single());

        Assert.NotNull(type.GetMethod(nameof(ProfileController.ChangePassword))!.GetCustomAttribute<EnableRateLimitingAttribute>());
        Assert.NotNull(type.GetMethod(nameof(ProfileController.RequestEmailChange))!.GetCustomAttribute<EnableRateLimitingAttribute>());
    }

    [Fact]
    public async Task MissingClaim_Returns401_ForProtectedEndpoints()
    {
        var c = Controller(new FakeService(), withUser: false);
        Assert.IsType<UnauthorizedResult>(await c.GetProfile());
        Assert.IsType<UnauthorizedResult>(await c.UpdateProfile(new UpdateAdminProfileDto { FirstName = "A", LastName = "B" }));
        Assert.IsType<UnauthorizedResult>(await c.ChangePassword(new ChangeAdminPasswordDto { CurrentPassword = "x", NewPassword = "NewPass123!", ConfirmPassword = "NewPass123!" }));
        Assert.IsType<UnauthorizedResult>(await c.RequestEmailChange(new ChangeAdminEmailDto { NewEmail = "a@b.com", CurrentPassword = "x" }));
    }

    [Fact]
    public async Task Get_And_Update_ReturnExpectedResponses()
    {
        var svc = new FakeService { ProfileResult = new AdminProfileResult<AdminProfileDto>(new AdminProfileDto { FullName = "Super Admin", Email = "a@b.com", CreatedAt = DateTime.UtcNow }) };
        var c = Controller(svc);
        var get = Assert.IsType<OkObjectResult>(await c.GetProfile());
        Assert.IsType<AdminProfileDto>(get.Value);
        var upd = Assert.IsType<OkObjectResult>(await c.UpdateProfile(new UpdateAdminProfileDto { FirstName = "A", LastName = "B" }));
        Assert.IsType<AdminProfileDto>(upd.Value);
        Assert.Equal("admin-1", svc.LastUserId);
    }

    [Fact]
    public async Task ChangePassword_MapsSuccessAndError()
    {
        var svc = new FakeService { BoolResult = new AdminProfileResult<bool>(true) };
        var c = Controller(svc);
        Assert.IsType<NoContentResult>(await c.ChangePassword(new ChangeAdminPasswordDto { CurrentPassword = "OldPass123!", NewPassword = "NewPass123!", ConfirmPassword = "NewPass123!" }));

        svc.BoolResult = new AdminProfileResult<bool>(false, AdminProfileError.InvalidRequest, "current_password_incorrect");
        var bad = Assert.IsType<BadRequestObjectResult>(await c.ChangePassword(new ChangeAdminPasswordDto { CurrentPassword = "bad", NewPassword = "NewPass123!", ConfirmPassword = "NewPass123!" }));
        Assert.Contains("current_password_incorrect", bad.Value!.ToString());
    }

    [Fact]
    public async Task RequestEmailChange_MapsSuccessCodes()
    {
        var svc = new FakeService { BoolResult = new AdminProfileResult<bool>(true) };
        var c = Controller(svc);
        var ok = Assert.IsType<OkObjectResult>(await c.RequestEmailChange(new ChangeAdminEmailDto { NewEmail = "new@b.com", CurrentPassword = "OldPass123!" }));
        Assert.Contains("email_change_confirmation_sent", ok.Value!.ToString());

        svc.BoolResult = new AdminProfileResult<bool>(false);
        var same = Assert.IsType<OkObjectResult>(await c.RequestEmailChange(new ChangeAdminEmailDto { NewEmail = "new@b.com", CurrentPassword = "OldPass123!" }));
        Assert.Contains("email_unchanged", same.Value!.ToString());
    }

    [Fact]
    public void ShowEmailChangeConfirmation_ValidatesAndReturnsHtml()
    {
        var c = Controller(new FakeService());
        var bad = Assert.IsType<BadRequestObjectResult>(c.ShowEmailChangeConfirmation("", "a@b.com", "t"));
        Assert.Contains("invalid_confirmation", bad.Value!.ToString());

        var ok = Assert.IsType<ContentResult>(c.ShowEmailChangeConfirmation("u1", "a+b@example.com", "tok/en"));
        Assert.Equal("text/html; charset=utf-8", ok.ContentType);
        Assert.Contains("action=\"/api/Admin/Profile/confirm-email-change\"", ok.Content);
        Assert.Contains("name=\"UserId\" value=\"u1\"", ok.Content);
        Assert.Contains("a&#x2B;b@example.com", ok.Content);
        Assert.Contains("no-store", c.Response.Headers["Cache-Control"].ToString());
        Assert.Contains("no-referrer", c.Response.Headers["Referrer-Policy"].ToString());
        Assert.Contains("default-src 'none'", c.Response.Headers["Content-Security-Policy"].ToString());
    }

    [Fact]
    public async Task ConfirmEmailChange_ReturnsOkOrError()
    {
        var svc = new FakeService { BoolResult = new AdminProfileResult<bool>(true) };
        var c = Controller(svc);
        var ok = Assert.IsType<OkObjectResult>(await c.ConfirmEmailChange(new ConfirmAdminEmailChangeDto { UserId = "u", NewEmail = "n@b.com", Token = "t" }));
        Assert.Contains("email_change_confirmed", ok.Value!.ToString());

        svc.BoolResult = new AdminProfileResult<bool>(false, AdminProfileError.InvalidRequest, "email_change_token_invalid_or_expired");
        var bad = Assert.IsType<BadRequestObjectResult>(await c.ConfirmEmailChange(new ConfirmAdminEmailChangeDto { UserId = "u", NewEmail = "n@b.com", Token = "t" }));
        Assert.Contains("email_change_token_invalid_or_expired", bad.Value!.ToString());
    }

    private static ProfileController Controller(FakeService svc, bool withUser = true)
    {
        var http = new DefaultHttpContext();
        if (withUser)
        {
            http.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "admin-1") }, "test"));
        }
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["AppUrls:ApiBaseUrl"] = "https://api.example.com" }).Build();
        return new ProfileController(svc, config) { ControllerContext = new ControllerContext { HttpContext = http } };
    }

    private sealed class FakeService : IAdminProfileService
    {
        public AdminProfileResult<AdminProfileDto> ProfileResult { get; set; } = new(new AdminProfileDto { FullName = "Super Admin", Email = "admin@capnexa.local", CreatedAt = DateTime.UtcNow });
        public AdminProfileResult<bool> BoolResult { get; set; } = new(true);
        public string? LastUserId { get; private set; }

        public Task<AdminProfileResult<AdminProfileDto>> GetProfileAsync(string userId) { LastUserId = userId; return Task.FromResult(ProfileResult); }
        public Task<AdminProfileResult<AdminProfileDto>> UpdateProfileAsync(string adminUserId, UpdateAdminProfileDto request, string? ipAddress) { LastUserId = adminUserId; return Task.FromResult(ProfileResult); }
        public Task<AdminProfileResult<bool>> ChangePasswordAsync(string adminUserId, ChangeAdminPasswordDto request, string? ipAddress) { LastUserId = adminUserId; return Task.FromResult(BoolResult); }
        public Task<AdminProfileResult<bool>> RequestEmailChangeAsync(string adminUserId, ChangeAdminEmailDto request, string apiBaseUrl) { LastUserId = adminUserId; return Task.FromResult(BoolResult); }
        public Task<AdminProfileResult<bool>> ConfirmEmailChangeAsync(ConfirmAdminEmailChangeDto request, string? ipAddress) => Task.FromResult(BoolResult);
    }
}
