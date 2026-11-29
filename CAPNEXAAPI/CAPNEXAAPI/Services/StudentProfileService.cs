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
using Microsoft.Extensions.Logging;

namespace CAPNEXAAPI.Services;

public sealed class StudentProfileService : IStudentProfileService
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly IRepository<StudentProfile> _studentProfiles;
    private readonly IRepository<Team> _teams;
    private readonly IRepository<TeamMember> _teamMembers;
    private readonly IRepository<Project> _projects;
    private readonly IEmailSender _emailSender;
    private readonly IRefreshTokenService _refreshTokens;
    private readonly IConfiguration _configuration;
    private readonly ApplicationDbContext _db;
    private readonly IRepository<AuditLog> _auditLogs;
    private readonly ILogger<StudentProfileService> _logger;
    private readonly ISecurityAuditService? _securityAudit;

    public StudentProfileService(
        UserManager<ApplicationUser> users,
        IRepository<StudentProfile> studentProfiles,
        IRepository<Team> teams,
        IRepository<TeamMember> teamMembers,
        IRepository<Project> projects,
        IEmailSender emailSender,
        IRefreshTokenService refreshTokens,
        IConfiguration configuration,
        ApplicationDbContext db,
        IRepository<AuditLog> auditLogs,
        ILogger<StudentProfileService> logger,
        ISecurityAuditService? securityAudit = null)
    {
        _users = users;
        _studentProfiles = studentProfiles;
        _teams = teams;
        _teamMembers = teamMembers;
        _projects = projects;
        _emailSender = emailSender;
        _refreshTokens = refreshTokens;
        _configuration = configuration;
        _db = db;
        _auditLogs = auditLogs;
        _logger = logger;
        _securityAudit = securityAudit;
    }

    public async Task<ProfileOperationResult<StudentProfileDto>> GetOwnProfileAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null)
            return Failure<StudentProfileDto>(ProfileOperationError.NotFound, "user_not_found");
        if (!user.IsActive)
        {
            await RecordDisabledAccessAsync(userId);
            return Failure<StudentProfileDto>(ProfileOperationError.Forbidden, "account_disabled");
        }

        return Success(await BuildProfileAsync(user));
    }

    public async Task<ProfileOperationResult<StudentProfileDto>> UpdateOwnProfileAsync(
        string userId,
        UpdateStudentProfileDto request,
        string? ipAddress)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null)
            return Failure<StudentProfileDto>(ProfileOperationError.NotFound, "user_not_found");
        if (!user.IsActive)
        {
            await RecordDisabledAccessAsync(userId);
            return Failure<StudentProfileDto>(ProfileOperationError.Forbidden, "account_disabled");
        }

        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();
        var namesChanged =
            !string.Equals(firstName, user.FirstName, StringComparison.Ordinal) ||
            !string.Equals(lastName, user.LastName, StringComparison.Ordinal);

        user.FirstName = firstName;
        user.LastName = lastName;

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var updateResult = await _users.UpdateAsync(user);
        if (!updateResult.Succeeded)
            return Failure<StudentProfileDto>(ProfileOperationError.InvalidRequest, "profile_update_failed");

        if (namesChanged)
        {
            await AddAuditAsync(
                userId,
                ipAddress,
                "StudentProfileUpdated",
                "ApplicationUser",
                user.Id,
                "Student profile updated.");
            await _auditLogs.CommitAsync();
        }

        await transaction.CommitAsync();

        return Success(await BuildProfileAsync(user));
    }

    public async Task<ProfileOperationResult<bool>> ChangeOwnPasswordAsync(
        string userId,
        ChangeStudentPasswordDto request,
        string? ipAddress)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null)
            return Failure<bool>(ProfileOperationError.NotFound, "user_not_found");
        if (!user.IsActive)
        {
            await RecordDisabledAccessAsync(userId);
            return Failure<bool>(ProfileOperationError.Forbidden, "account_disabled");
        }

        var hasPassword = await _users.HasPasswordAsync(user);
        if (hasPassword && string.IsNullOrWhiteSpace(request.CurrentPassword))
        {
            await RecordPasswordChangeFailureAsync(userId, SecurityAuditReasons.CurrentPasswordRequired);
            return Failure<bool>(ProfileOperationError.InvalidRequest, "current_password_required");
        }

        if (!hasPassword && !await _users.IsEmailConfirmedAsync(user))
        {
            await RecordPasswordChangeFailureAsync(userId, SecurityAuditReasons.EmailUnconfirmed);
            return Failure<bool>(ProfileOperationError.Forbidden, "email_not_confirmed");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var passwordResult = hasPassword
            ? await _users.ChangePasswordAsync(user, request.CurrentPassword!, request.NewPassword)
            : await _users.AddPasswordAsync(user, request.NewPassword);

        if (!passwordResult.Succeeded)
        {
            var errorCode = passwordResult.Errors.Any(error => error.Code == "PasswordMismatch")
                ? "current_password_incorrect"
                : "password_policy_failed";
            await RecordPasswordChangeFailureAsync(
                userId,
                errorCode == "current_password_incorrect"
                    ? SecurityAuditReasons.CurrentPasswordIncorrect
                    : SecurityAuditReasons.PasswordPolicyFailed);
            return Failure<bool>(ProfileOperationError.InvalidRequest, errorCode);
        }

        await _refreshTokens.RevokeAllAsync(userId);
        await AddAuditAsync(
            userId,
            ipAddress,
            "PasswordChanged",
            "ApplicationUser",
            user.Id,
            "Password changed successfully.");
        await _auditLogs.CommitAsync();
        await transaction.CommitAsync();

        return Success(true);
    }

    public async Task<ProfileOperationResult<StudentProfileDto>> CompleteOwnProfileAsync(
        string userId,
        CompleteStudentProfileDto request,
        string? ipAddress)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null)
            return Failure<StudentProfileDto>(ProfileOperationError.NotFound, "user_not_found");
        if (!user.IsActive)
        {
            await RecordDisabledAccessAsync(userId);
            return Failure<StudentProfileDto>(ProfileOperationError.Forbidden, "account_disabled");
        }

        var studentNumber = request.StudentNumber.Trim();
        var department = request.Department.Trim();
        var academicYear = request.AcademicYear.Trim();

        if (string.IsNullOrWhiteSpace(studentNumber) ||
            string.IsNullOrWhiteSpace(department) ||
            string.IsNullOrWhiteSpace(academicYear))
            return Failure<StudentProfileDto>(ProfileOperationError.InvalidRequest, "required_academic_fields_missing");

        if (await _studentProfiles.GetOneAsync(profile => profile.UserId == userId) is not null)
            return Failure<StudentProfileDto>(ProfileOperationError.Conflict, "academic_profile_already_completed");

        if (await _studentProfiles.GetOneAsync(profile => profile.StudentNumber == studentNumber) is not null)
            return Failure<StudentProfileDto>(ProfileOperationError.Conflict, "student_number_already_in_use");

        var profile = new StudentProfile
        {
            UserId = userId,
            StudentNumber = studentNumber,
            Department = department,
            AcademicYear = academicYear,
            Level = string.IsNullOrWhiteSpace(request.Level) ? null : request.Level.Trim()
        };

        await using var transaction = await _db.Database.BeginTransactionAsync();

        await _studentProfiles.CreateAsync(profile);
        await _studentProfiles.CommitAsync();

        await AddAuditAsync(
            userId,
            ipAddress,
            "AcademicProfileCompleted",
            "StudentProfile",
            profile.Id.ToString(),
            "Academic profile completed.");
        await _auditLogs.CommitAsync();
        await transaction.CommitAsync();

        return Success(await BuildProfileAsync(user));
    }

    public async Task<ProfileOperationResult<bool>> RequestEmailChangeAsync(
        string userId,
        string newEmail,
        string? ipAddress)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null)
            return Failure<bool>(ProfileOperationError.NotFound, "user_not_found");
        if (!user.IsActive)
        {
            await RecordDisabledAccessAsync(userId);
            return Failure<bool>(ProfileOperationError.Forbidden, "account_disabled");
        }

        newEmail = newEmail.Trim();
        if (string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
            return Success(false);

        var existingEmailUser = await _users.FindByEmailAsync(newEmail);
        if (existingEmailUser is not null && existingEmailUser.Id != user.Id)
            return Failure<bool>(ProfileOperationError.Conflict, "email_already_in_use");

        var existingNameUser = await _users.FindByNameAsync(newEmail);
        if (existingNameUser is not null && existingNameUser.Id != user.Id)
            return Failure<bool>(ProfileOperationError.Conflict, "email_already_in_use");

        var token = await _users.GenerateChangeEmailTokenAsync(user, newEmail);
        var apiBaseUrl = _configuration["AppUrls:ApiBaseUrl"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(apiBaseUrl) ||
            !Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiUri) ||
            apiUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("AppUrls:ApiBaseUrl must be an absolute HTTPS URL.");
        }

        var confirmationUrl = QueryHelpers.AddQueryString(
            $"{apiBaseUrl}/api/Student/Profile/confirm-email-change",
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
            return Failure<bool>(ProfileOperationError.ServiceUnavailable, "email_service_unavailable");
        }
        catch (InvalidOperationException)
        {
            return Failure<bool>(ProfileOperationError.ServiceUnavailable, "email_service_unavailable");
        }

        var audit = await AddAuditAsync(
            userId,
            ipAddress,
            "EmailChangeRequested",
            "ApplicationUser",
            user.Id,
            "Email change confirmation requested.");
        try
        {
            await _auditLogs.CommitAsync();
        }
        catch (Exception)
        {
            _auditLogs.Delete(audit);
            _logger.LogWarning("Student email change request audit could not be saved.");
        }

        return Success(true);
    }

    public async Task<ProfileOperationResult<bool>> ConfirmEmailChangeAsync(
        string userId,
        string newEmail,
        string token,
        string? ipAddress)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null)
        {
            await RecordEmailChangeFailureAsync(null, SecurityAuditReasons.UserNotFound, newEmail);
            return Failure<bool>(ProfileOperationError.NotFound, "user_not_found");
        }
        if (!user.IsActive)
        {
            await RecordEmailChangeFailureAsync(user.Id, SecurityAuditReasons.AccountDisabled, newEmail);
            return Failure<bool>(ProfileOperationError.Forbidden, "account_disabled");
        }

        newEmail = newEmail.Trim();
        var maskedNewEmail = SecurityIdentifierMasker.MaskEmail(newEmail);
        var existingEmailUser = await _users.FindByEmailAsync(newEmail);
        if (existingEmailUser is not null && existingEmailUser.Id != user.Id)
        {
            await RecordEmailChangeFailureAsync(user.Id, SecurityAuditReasons.EmailInUse, maskedNewEmail);
            return Failure<bool>(ProfileOperationError.Conflict, "email_already_in_use");
        }

        var existingNameUser = await _users.FindByNameAsync(newEmail);
        if (existingNameUser is not null && existingNameUser.Id != user.Id)
        {
            await RecordEmailChangeFailureAsync(user.Id, SecurityAuditReasons.EmailInUse, maskedNewEmail);
            return Failure<bool>(ProfileOperationError.Conflict, "email_already_in_use");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var emailResult = await _users.ChangeEmailAsync(user, newEmail, token);
        if (!emailResult.Succeeded)
        {
            await RecordEmailChangeFailureAsync(user.Id, SecurityAuditReasons.EmailChangeTokenInvalid, maskedNewEmail);
            return Failure<bool>(ProfileOperationError.InvalidRequest, "email_change_token_invalid_or_expired");
        }

        var usernameResult = await _users.SetUserNameAsync(user, newEmail);
        if (!usernameResult.Succeeded)
        {
            if (usernameResult.Errors.Any(error => error.Code == "DuplicateUserName"))
            {
                await RecordEmailChangeFailureAsync(user.Id, SecurityAuditReasons.EmailInUse, maskedNewEmail);
                return Failure<bool>(ProfileOperationError.Conflict, "email_already_in_use");
            }

            await RecordEmailChangeFailureAsync(user.Id, SecurityAuditReasons.EmailChangeFailed, maskedNewEmail);
            return Failure<bool>(ProfileOperationError.InvalidRequest, "email_change_failed");
        }

        await AddAuditAsync(
            user.Id,
            ipAddress,
            "EmailChanged",
            "ApplicationUser",
            user.Id,
            "Email address changed successfully.");
        await _auditLogs.CommitAsync();
        await transaction.CommitAsync();

        return Success(true);
    }

    public async Task<ProfileOperationResult<StudentProfileDto>> GetStudentProfileForAdminAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null || !await _users.IsInRoleAsync(user, CD.STUDENT_ROLE))
            return Failure<StudentProfileDto>(ProfileOperationError.NotFound, "student_not_found");

        return Success(await BuildProfileAsync(user));
    }

    private async Task<StudentProfileDto> BuildProfileAsync(ApplicationUser user)
    {
        var profile = await _studentProfiles.GetOneAsync(item => item.UserId == user.Id, IsTracking: false);
        var teams = new Dictionary<int, StudentTeamDto>();
        if (profile is not null)
        {
            var memberships = await _teamMembers.GetAllAsync(item => item.StudentId == profile.Id, IsTracking: false);
            var createdTeams = await _teams.GetAllAsync(item => item.CreatedByStudentId == profile.Id, IsTracking: false);
            var teamIds = memberships.Select(item => item.TeamId)
                .Concat(createdTeams.Select(item => item.Id))
                .Distinct()
                .ToArray();
            var teamRecords = await _teams.GetAllAsync(item => teamIds.Contains(item.Id), IsTracking: false);
            var teamsById = teamRecords.ToDictionary(item => item.Id);
            var projects = await _projects.GetAllAsync(item => teamIds.Contains(item.TeamId), IsTracking: false);

            foreach (var membership in memberships)
            {
                if (!teamsById.TryGetValue(membership.TeamId, out var team))
                    continue;

                teams[team.Id] = new StudentTeamDto
                {
                    TeamId = team.Id,
                    Name = team.Name,
                    TeamCode = team.TeamCode,
                    IsLeader = membership.IsLeader,
                    IsCreator = team.CreatedByStudentId == profile.Id,
                    JoinedAt = membership.JoinedAt,
                    Projects = projects.Where(project => project.TeamId == team.Id).Select(project => new StudentProjectDto
                    {
                        ProjectId = project.Id,
                        Title = project.Title,
                        Status = project.Status,
                        CreatedAt = project.CreatedAt
                    }).ToArray()
                };
            }

            foreach (var team in createdTeams)
            {
                if (teams.ContainsKey(team.Id))
                    continue;

                teams[team.Id] = new StudentTeamDto
                {
                    TeamId = team.Id,
                    Name = team.Name,
                    TeamCode = team.TeamCode,
                    IsCreator = true,
                    Projects = projects.Where(project => project.TeamId == team.Id).Select(project => new StudentProjectDto
                    {
                        ProjectId = project.Id,
                        Title = project.Title,
                        Status = project.Status,
                        CreatedAt = project.CreatedAt
                    }).ToArray()
                };
            }
        }

        var academicProfileComplete = profile is not null &&
                                      !string.IsNullOrWhiteSpace(profile.StudentNumber) &&
                                      !string.IsNullOrWhiteSpace(profile.Department) &&
                                      !string.IsNullOrWhiteSpace(profile.AcademicYear);

        return new StudentProfileDto
        {
            UserId = user.Id,
            Email = user.Email,
            EmailConfirmed = user.EmailConfirmed,
            FirstName = user.FirstName,
            LastName = user.LastName,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            AcademicProfileComplete = academicProfileComplete,
            StudentNumber = profile?.StudentNumber,
            Department = profile?.Department,
            AcademicYear = profile?.AcademicYear,
            Level = profile?.Level,
            Teams = teams.Values.OrderBy(team => team.Name).ToArray()
        };
    }

    private Task RecordPasswordChangeFailureAsync(string userId, string reasonCode)
        => _securityAudit?.RecordAsync(new SecurityAuditEntry
        {
            EventType = SecurityAuditEvents.PasswordChangeFailed,
            Outcome = SecurityAuditOutcomes.Failure,
            ReasonCode = reasonCode,
            ActorUserId = userId,
            TargetUserId = userId,
            Provider = SecurityAuditProviders.Password
        }) ?? Task.CompletedTask;

    private Task RecordEmailChangeFailureAsync(string? userId, string reasonCode, string? newEmail)
        => _securityAudit?.RecordAsync(new SecurityAuditEntry
        {
            EventType = SecurityAuditEvents.EmailChangeConfirmationFailed,
            Outcome = SecurityAuditOutcomes.Failure,
            ReasonCode = reasonCode,
            ActorUserId = userId,
            TargetUserId = userId,
            MaskedIdentifier = SecurityIdentifierMasker.MaskEmail(newEmail)
        }) ?? Task.CompletedTask;

    private Task RecordDisabledAccessAsync(string userId)
        => _securityAudit?.RecordAsync(new SecurityAuditEntry
        {
            EventType = SecurityAuditEvents.UnauthorizedResourceAccess,
            Outcome = SecurityAuditOutcomes.Failure,
            ReasonCode = SecurityAuditReasons.AccountDisabled,
            ActorUserId = userId,
            TargetUserId = userId,
            ResourceType = SecurityAuditResourceTypes.Account,
            ResourceId = userId
        }) ?? Task.CompletedTask;

    private async Task<AuditLog> AddAuditAsync(
        string userId,
        string? ipAddress,
        string action,
        string entityName,
        string entityId,
        string description)
    {
        var audit = new AuditLog
        {
            UserId = userId,
            IpAddress = ipAddress,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Description = description
        };
        await _auditLogs.CreateAsync(audit);
        return audit;
    }

    private static ProfileOperationResult<T> Success<T>(T value)
        => new(value);

    private static ProfileOperationResult<T> Failure<T>(ProfileOperationError error, string code)
        => new(default, error, code);
}
