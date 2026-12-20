using System.Net;
using System.Net.Mail;
using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CAPNEXAAPI.Services;

public sealed class AdminProfileService : IAdminProfileService
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly IEmailSender _emailSender;
    private readonly IRefreshTokenService _refreshTokens;
    private readonly IConfiguration _configuration;
    private readonly ApplicationDbContext _db;
    private readonly IRepository<AuditLog> _auditLogs;
    private readonly ILogger<AdminProfileService> _logger;

    public AdminProfileService(
        UserManager<ApplicationUser> users,
        IEmailSender emailSender,
        IRefreshTokenService refreshTokens,
        IConfiguration configuration,
        ApplicationDbContext db,
        IRepository<AuditLog> auditLogs,
        ILogger<AdminProfileService> logger)
    {
        _users = users;
        _emailSender = emailSender;
        _refreshTokens = refreshTokens;
        _configuration = configuration;
        _db = db;
        _auditLogs = auditLogs;
        _logger = logger;
    }

    public async Task<AdminProfileResult<AdminProfileDto>> GetProfileAsync(string userId)
    {
        var user = await GetAdminUserAsync(userId);
        if (user.Error != AdminProfileError.None)
            return Failure<AdminProfileDto>(user.Error, user.ErrorCode);

        return Success(MapProfile(user.Value!));
    }

    public async Task<AdminProfileResult<AdminProfileDto>> UpdateProfileAsync(
        string adminUserId,
        UpdateAdminProfileDto request,
        string? ipAddress)
    {
        var userResult = await GetAdminUserAsync(adminUserId, track: true);
        if (userResult.Error != AdminProfileError.None)
            return Failure<AdminProfileDto>(userResult.Error, userResult.ErrorCode);

        var user = userResult.Value!;
        var firstName = (request.FirstName ?? string.Empty).Trim();
        var lastName = (request.LastName ?? string.Empty).Trim();

        if (firstName.Length < 2 || firstName.Length > 100 ||
            lastName.Length < 2 || lastName.Length > 100)
        {
            return Failure<AdminProfileDto>(
                AdminProfileError.InvalidRequest,
                "invalid_profile_payload");
        }

        var namesChanged =
            !string.Equals(firstName, user.FirstName, StringComparison.Ordinal) ||
            !string.Equals(lastName, user.LastName, StringComparison.Ordinal);

        if (!namesChanged)
            return Success(MapProfile(user));

        user.FirstName = firstName;
        user.LastName = lastName;

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var updateResult = await _users.UpdateAsync(user);
        if (!updateResult.Succeeded)
            return Failure<AdminProfileDto>(AdminProfileError.InvalidRequest, "profile_update_failed");

        await _auditLogs.CreateAsync(new AuditLog
        {
            UserId = user.Id,
            Action = "AdminProfileUpdated",
            EntityName = "ApplicationUser",
            EntityId = user.Id,
            Description = "Admin profile updated."
        });
        await _auditLogs.CommitAsync();
        await transaction.CommitAsync();

        return Success(MapProfile(user));
    }

    public async Task<AdminProfileResult<bool>> ChangePasswordAsync(
        string adminUserId,
        ChangeAdminPasswordDto request,
        string? ipAddress)
    {
        var userResult = await GetAdminUserAsync(adminUserId, track: true);
        if (userResult.Error != AdminProfileError.None)
            return Failure<bool>(userResult.Error, userResult.ErrorCode);

        var user = userResult.Value!;

        if (string.IsNullOrWhiteSpace(request.CurrentPassword))
            return Failure<bool>(AdminProfileError.InvalidRequest, "current_password_incorrect");

        var currentPasswordValid = await _users.CheckPasswordAsync(user, request.CurrentPassword);
        if (!currentPasswordValid)
            return Failure<bool>(AdminProfileError.InvalidRequest, "current_password_incorrect");

        if (await _users.CheckPasswordAsync(user, request.NewPassword))
            return Failure<bool>(AdminProfileError.InvalidRequest, "password_unchanged");

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var passwordResult = await _users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!passwordResult.Succeeded)
        {
            var code = passwordResult.Errors.Any(error => error.Code == "PasswordMismatch")
                ? "current_password_incorrect"
                : "password_policy_failed";
            return Failure<bool>(AdminProfileError.InvalidRequest, code);
        }

        await _refreshTokens.RevokeAllAsync(user.Id);
        await _auditLogs.CreateAsync(new AuditLog
        {
            UserId = user.Id,
            Action = "AdminPasswordChanged",
            EntityName = "ApplicationUser",
            EntityId = user.Id,
            Description = "Admin password changed."
        });
        await _auditLogs.CommitAsync();
        await transaction.CommitAsync();

        return Success(true);
    }

    public async Task<AdminProfileResult<bool>> RequestEmailChangeAsync(
        string adminUserId,
        ChangeAdminEmailDto request,
        string apiBaseUrl)
    {
        var userResult = await GetAdminUserAsync(adminUserId, track: true);
        if (userResult.Error != AdminProfileError.None)
            return Failure<bool>(userResult.Error, userResult.ErrorCode);

        var user = userResult.Value!;

        if (string.IsNullOrWhiteSpace(request.CurrentPassword) ||
            !await _users.CheckPasswordAsync(user, request.CurrentPassword))
        {
            return Failure<bool>(AdminProfileError.InvalidRequest, "current_password_incorrect");
        }

        var newEmail = (request.NewEmail ?? string.Empty).Trim();
        if (string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
            return Success(false);

        var existingEmailUser = await _users.FindByEmailAsync(newEmail);
        if (existingEmailUser is not null && existingEmailUser.Id != user.Id)
            return Failure<bool>(AdminProfileError.Conflict, "email_already_in_use");

        var existingNameUser = await _users.FindByNameAsync(newEmail);
        if (existingNameUser is not null && existingNameUser.Id != user.Id)
            return Failure<bool>(AdminProfileError.Conflict, "email_already_in_use");

        var normalizedApiBaseUrl = (apiBaseUrl ?? string.Empty).TrimEnd('/');
        if (string.IsNullOrWhiteSpace(normalizedApiBaseUrl) ||
            !Uri.TryCreate(normalizedApiBaseUrl, UriKind.Absolute, out var apiUri) ||
            apiUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("AppUrls:ApiBaseUrl must be an absolute HTTPS URL.");
        }

        var token = await _users.GenerateChangeEmailTokenAsync(user, newEmail);
        var confirmationUrl = QueryHelpers.AddQueryString(
            $"{normalizedApiBaseUrl}/api/Admin/Profile/confirm-email-change",
            new Dictionary<string, string?>
            {
                ["userId"] = user.Id,
                ["newEmail"] = newEmail,
                ["token"] = token
            });

        var htmlMessage = $"""
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:auto">
              <h2>Confirm your new email</h2>
              <p>Confirm the email address {WebUtility.HtmlEncode(newEmail)} for your CAPNEXA account.</p>
              <p><a href="{WebUtility.HtmlEncode(confirmationUrl)}">Confirm email address</a></p>
              <p>If you did not request this change, you can ignore this message.</p>
            </div>
            """;

        try
        {
            await _emailSender.SendEmailAsync(newEmail, "CAPNEXA - Confirm email change", htmlMessage);
        }
        catch (SmtpException)
        {
            return Failure<bool>(AdminProfileError.ServiceUnavailable, "email_service_unavailable");
        }
        catch (InvalidOperationException)
        {
            return Failure<bool>(AdminProfileError.ServiceUnavailable, "email_service_unavailable");
        }

        return Success(true);
    }

    public async Task<AdminProfileResult<bool>> ConfirmEmailChangeAsync(
        ConfirmAdminEmailChangeDto request,
        string? ipAddress)
    {
        var user = await _users.FindByIdAsync(request.UserId);
        if (user is null || !await _users.IsInRoleAsync(user, CD.ADMIN_ROLE))
            return Failure<bool>(AdminProfileError.InvalidRequest, "email_change_token_invalid_or_expired");

        if (!user.IsActive)
            return Failure<bool>(AdminProfileError.Forbidden, "account_disabled");

        var newEmail = (request.NewEmail ?? string.Empty).Trim();

        var existingEmailUser = await _users.FindByEmailAsync(newEmail);
        if (existingEmailUser is not null && existingEmailUser.Id != user.Id)
            return Failure<bool>(AdminProfileError.Conflict, "email_already_in_use");

        var existingNameUser = await _users.FindByNameAsync(newEmail);
        if (existingNameUser is not null && existingNameUser.Id != user.Id)
            return Failure<bool>(AdminProfileError.Conflict, "email_already_in_use");

        var oldEmail = user.Email;

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var emailResult = await _users.ChangeEmailAsync(user, newEmail, request.Token);
        if (!emailResult.Succeeded)
            return Failure<bool>(AdminProfileError.InvalidRequest, "email_change_token_invalid_or_expired");

        // Login resolves accounts by email (AuthService.LoginAsync uses FindByEmailAsync).
        // The seeded admin may have a configured UserName (e.g. "admin") that differs from email.
        // Only align UserName when it currently equals the old email; otherwise preserve it.
        if (!string.IsNullOrWhiteSpace(oldEmail) &&
            string.Equals(user.UserName, oldEmail, StringComparison.OrdinalIgnoreCase))
        {
            var usernameResult = await _users.SetUserNameAsync(user, newEmail);
            if (!usernameResult.Succeeded)
            {
                if (usernameResult.Errors.Any(error => error.Code == "DuplicateUserName"))
                    return Failure<bool>(AdminProfileError.Conflict, "email_already_in_use");

                return Failure<bool>(AdminProfileError.InvalidRequest, "email_change_token_invalid_or_expired");
            }
        }

        await _refreshTokens.RevokeAllAsync(user.Id);
        await _auditLogs.CreateAsync(new AuditLog
        {
            UserId = user.Id,
            Action = "AdminEmailChanged",
            EntityName = "ApplicationUser",
            EntityId = user.Id,
            Description = "Admin email address changed."
        });
        await _auditLogs.CommitAsync();
        await transaction.CommitAsync();

        return Success(true);
    }

    private async Task<AdminProfileResult<ApplicationUser>> GetAdminUserAsync(string userId, bool track = false)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return Failure<ApplicationUser>(AdminProfileError.NotFound, "admin_not_found");

        var user = await _users.FindByIdAsync(userId);
        if (user is null)
            return Failure<ApplicationUser>(AdminProfileError.NotFound, "admin_not_found");

        if (!await _users.IsInRoleAsync(user, CD.ADMIN_ROLE))
            return Failure<ApplicationUser>(AdminProfileError.NotFound, "admin_not_found");

        if (!user.IsActive)
            return Failure<ApplicationUser>(AdminProfileError.Forbidden, "account_disabled");

        // UserManager returns tracked entities; "track" is a semantic hint for callers.
        // Read-only callers don't mutate, and we avoid loading extra data.
        return Success(user);
    }

    private static AdminProfileDto MapProfile(ApplicationUser user)
        => new()
        {
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            Email = user.Email,
            CreatedAt = user.CreatedAt
        };

    private static AdminProfileResult<T> Success<T>(T value) => new(value);

    private static AdminProfileResult<T> Failure<T>(AdminProfileError error, string? code)
        => new(default, error, code);
}
