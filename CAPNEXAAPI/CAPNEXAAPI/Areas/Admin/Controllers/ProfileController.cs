using System.Security.Claims;
using System.Text.Encodings.Web;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.Services;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;

namespace CAPNEXAAPI.Areas.Admin.Controllers;

[Area(CD.ADMIN_AREA)]
[ApiController]
[Authorize(Roles = CD.ADMIN_ROLE)]
[Route("api/[area]/[controller]")]
public sealed class ProfileController : ControllerBase
{
    private readonly IAdminProfileService _profiles;
    private readonly IConfiguration _configuration;

    public ProfileController(IAdminProfileService profiles, IConfiguration configuration)
    {
        _profiles = profiles;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> GetProfile()
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized();

        return ToResponse(await _profiles.GetProfileAsync(userId));
    }

    [HttpPut]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateAdminProfileDto request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized();

        return ToResponse(await _profiles.UpdateProfileAsync(
            userId,
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString()));
    }

    [HttpPost("password")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangeAdminPasswordDto request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized();

        var result = await _profiles.ChangePasswordAsync(
            userId,
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString());
        if (result.Succeeded)
            return NoContent();

        return ToError(result.Error, result.ErrorCode);
    }

    [HttpPost("email-change")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> RequestEmailChange([FromBody] ChangeAdminEmailDto request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
            return Unauthorized();

        var apiBaseUrl = _configuration["AppUrls:ApiBaseUrl"]?.TrimEnd('/') ?? string.Empty;
        var result = await _profiles.RequestEmailChangeAsync(userId, request, apiBaseUrl);
        if (!result.Succeeded)
            return ToError(result.Error, result.ErrorCode);

        return Ok(new
        {
            code = result.Value == true ? "email_change_confirmation_sent" : "email_unchanged",
            message = result.Value == true
                ? "A confirmation link was sent to the new email address."
                : "The requested email is already your current email."
        });
    }

    [HttpGet("confirm-email-change")]
    [AllowAnonymous]
    public IActionResult ShowEmailChangeConfirmation(
        [FromQuery] string userId,
        [FromQuery] string newEmail,
        [FromQuery] string token)
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(newEmail) ||
            string.IsNullOrWhiteSpace(token))
        {
            return BadRequest(new { code = "invalid_confirmation", message = "The confirmation link is invalid or incomplete." });
        }

        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; style-src 'unsafe-inline'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'";

        var encoder = HtmlEncoder.Default;
        var html = $$"""
            <!doctype html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Confirm email change</title>
            <style>body{font:16px Arial,sans-serif;max-width:36rem;margin:10vh auto;padding:0 1rem;color:#172033}button{padding:.7rem 1rem;background:#2563eb;color:white;border:0;border-radius:.4rem;cursor:pointer}</style></head>
            <body><h1>Confirm email change</h1><p>Change your CAPNEXA sign-in email to <strong>{{encoder.Encode(newEmail)}}</strong>?</p>
            <form method="post" action="/api/Admin/Profile/confirm-email-change">
              <input type="hidden" name="UserId" value="{{encoder.Encode(userId)}}">
              <input type="hidden" name="NewEmail" value="{{encoder.Encode(newEmail)}}">
              <input type="hidden" name="Token" value="{{encoder.Encode(token)}}">
              <button type="submit">Confirm email change</button>
            </form></body></html>
            """;
        return Content(html, "text/html; charset=utf-8");
    }

    [HttpPost("confirm-email-change")]
    [AllowAnonymous]
    [Consumes("application/x-www-form-urlencoded")]
    public async Task<IActionResult> ConfirmEmailChange([FromForm] ConfirmAdminEmailChangeDto request)
    {
        var result = await _profiles.ConfirmEmailChangeAsync(
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString());
        if (!result.Succeeded)
            return ToError(result.Error, result.ErrorCode);

        return Ok(new { code = "email_change_confirmed", message = "Your email address was updated successfully." });
    }

    private string? GetCurrentUserId()
        => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");

    private IActionResult ToResponse<T>(AdminProfileResult<T> result)
    {
        if (result.Succeeded)
            return Ok(result.Value);

        return ToError(result.Error, result.ErrorCode);
    }

    private IActionResult ToError(AdminProfileError error, string? code)
    {
        var message = code switch
        {
            "admin_not_found" => "The admin account was not found.",
            "account_disabled" => "This account has been disabled.",
            "invalid_profile_payload" => "First name and last name must be between 2 and 100 characters.",
            "profile_update_failed" => "The requested profile operation could not be completed.",
            "current_password_incorrect" => "The current password is incorrect.",
            "password_policy_failed" => "The new password does not meet the account password requirements.",
            "password_unchanged" => "The new password must be different from the current password.",
            "email_unchanged" => "The requested email is already your current email.",
            "email_already_in_use" => "This email address is already in use.",
            "email_service_unavailable" => "Email confirmation is temporarily unavailable. Please try again later.",
            "email_change_token_invalid_or_expired" => "The email confirmation link is invalid or has expired.",
            "invalid_confirmation" => "The confirmation link is invalid or incomplete.",
            _ => "The admin profile operation could not be completed."
        };

        var body = new { code = code ?? "admin_profile_operation_failed", message };
        return error switch
        {
            AdminProfileError.NotFound => NotFound(body),
            AdminProfileError.Forbidden => StatusCode(StatusCodes.Status403Forbidden, body),
            AdminProfileError.Conflict => Conflict(body),
            AdminProfileError.InvalidRequest => BadRequest(body),
            AdminProfileError.ServiceUnavailable => StatusCode(StatusCodes.Status503ServiceUnavailable, body),
            _ => StatusCode(StatusCodes.Status500InternalServerError, body)
        };
    }
}
