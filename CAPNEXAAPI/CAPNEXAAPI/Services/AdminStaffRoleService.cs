using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CAPNEXAAPI.Services;

public sealed class AdminStaffRoleService : IAdminStaffRoleService
{
    public const int MaximumPageSize = 100;
    public const int MaximumProjects = 20;
    private const int DepartmentMaxLength = 200;
    private const int SpecializationMaxLength = 200;
    private const int ResearchInterestsMaxLength = 2000;
    private const string LikeEscapeCharacter = "\\";

    private readonly UserManager<ApplicationUser> _users;
    private readonly IRepository<ApplicationUser> _userRepository;
    private readonly IRepository<IdentityUserRole<string>> _userRoles;
    private readonly IRepository<IdentityRole> _roles;
    private readonly IRepository<SupervisorProfile> _supervisors;
    private readonly IRepository<Project> _projects;
    private readonly IRepository<RefreshToken> _refreshTokens;
    private readonly IRepository<AuditLog> _auditLogs;
    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _configuration;

    public AdminStaffRoleService(
        UserManager<ApplicationUser> users,
        IRepository<ApplicationUser> userRepository,
        IRepository<IdentityUserRole<string>> userRoles,
        IRepository<IdentityRole> roles,
        IRepository<SupervisorProfile> supervisors,
        IRepository<Project> projects,
        IRepository<RefreshToken> refreshTokens,
        IRepository<AuditLog> auditLogs,
        ApplicationDbContext db,
        IConfiguration configuration)
    {
        _users = users;
        _userRepository = userRepository;
        _userRoles = userRoles;
        _roles = roles;
        _supervisors = supervisors;
        _projects = projects;
        _refreshTokens = refreshTokens;
        _auditLogs = auditLogs;
        _db = db;
        _configuration = configuration;
    }

    public async Task<AdminStaffRoleResult<AdminStaffRoleDto>> UpdateRoleAsync(
        string adminUserId,
        string targetUserId,
        UpdateStaffRoleDto? request)
    {
        try
        {
            if (request is null || string.IsNullOrWhiteSpace(request.Role))
                return Failure<AdminStaffRoleDto>(
                    AdminStaffRoleError.InvalidRequest,
                    "invalid_role_payload");

            var requestedRole = NormalizeRequestedRole(request.Role);
            if (requestedRole is null)
                return Failure<AdminStaffRoleDto>(
                    AdminStaffRoleError.InvalidRequest,
                    "invalid_role");

            if (string.IsNullOrWhiteSpace(targetUserId))
                return Failure<AdminStaffRoleDto>(
                    AdminStaffRoleError.NotFound,
                    "user_not_found");

            var user = await _users.FindByIdAsync(targetUserId);
            if (user is null)
                return Failure<AdminStaffRoleDto>(
                    AdminStaffRoleError.NotFound,
                    "user_not_found");

            var isAdmin = await _users.IsInRoleAsync(user, CD.ADMIN_ROLE);
            var isSupervisor = await _users.IsInRoleAsync(user, CD.SUPERVISOR_ROLE);

            if (!isAdmin && !isSupervisor)
                return Failure<AdminStaffRoleDto>(
                    AdminStaffRoleError.Conflict,
                    "user_not_staff");

            if (string.Equals(targetUserId, adminUserId, StringComparison.Ordinal))
                return Failure<AdminStaffRoleDto>(
                    AdminStaffRoleError.Conflict,
                    "cannot_change_own_role");

            var currentRole = isSupervisor ? CD.SUPERVISOR_ROLE : CD.ADMIN_ROLE;
            if (string.Equals(currentRole, requestedRole, StringComparison.Ordinal))
                return Success(await BuildRoleDtoAsync(user, currentRole));

            if (!user.IsActive)
                return Failure<AdminStaffRoleDto>(
                    AdminStaffRoleError.Conflict,
                    "user_inactive");

            var seedAdminEmail = _configuration["SeedAdmin:Email"];
            if (!string.IsNullOrWhiteSpace(seedAdminEmail) &&
                string.Equals(user.Email, seedAdminEmail, StringComparison.OrdinalIgnoreCase))
                return Failure<AdminStaffRoleDto>(
                    AdminStaffRoleError.Conflict,
                    "protected_admin");

            if (string.Equals(currentRole, CD.SUPERVISOR_ROLE, StringComparison.Ordinal))
            {
                return await PromoteSupervisorToAdminAsync(adminUserId, user);
            }

            return await DemoteAdminToSupervisorAsync(adminUserId, user, request);
        }
        catch (Exception)
        {
            return Failure<AdminStaffRoleDto>(
                AdminStaffRoleError.OperationFailed,
                "staff_role_update_failed");
        }
    }

    public async Task<AdminStaffRoleResult<AdminStaffAdminListDto>> GetAdminsAsync(
        string adminUserId,
        AdminStaffAdminsQueryDto query)
    {
        try
        {
            if (query.Page < 1 || query.PageSize < 1 || query.PageSize > MaximumPageSize)
                return Failure<AdminStaffAdminListDto>(
                    AdminStaffRoleError.InvalidRequest,
                    "invalid_pagination");

            var adminRoleId = await _roles.GetQueryable()
                .Where(role => role.NormalizedName == CD.ADMIN_ROLE.ToUpperInvariant())
                .Select(role => role.Id)
                .FirstOrDefaultAsync();

            if (adminRoleId is null)
            {
                return Success(new AdminStaffAdminListDto
                {
                    Items = [],
                    Page = query.Page,
                    PageSize = query.PageSize,
                    TotalCount = 0,
                    TotalPages = 0
                });
            }

            var adminUserIds = _userRoles.GetQueryable()
                .Where(link => link.RoleId == adminRoleId)
                .Select(link => link.UserId);

            var admins = _userRepository.GetQueryable()
                .Where(user => adminUserIds.Contains(user.Id));

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var pattern = ContainsPattern(query.Search);
                admins = admins.Where(user =>
                    EF.Functions.Like(user.FirstName, pattern, LikeEscapeCharacter) ||
                    EF.Functions.Like(user.LastName, pattern, LikeEscapeCharacter) ||
                    (user.Email != null &&
                     EF.Functions.Like(user.Email, pattern, LikeEscapeCharacter)));
            }

            if (query.IsActive.HasValue)
                admins = admins.Where(user => user.IsActive == query.IsActive.Value);

            var totalCount = await admins.CountAsync();
            var seedAdminEmail = _configuration["SeedAdmin:Email"];

            var rows = await admins
                .OrderBy(user => user.LastName)
                .ThenBy(user => user.FirstName)
                .ThenBy(user => user.Id)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .Select(user => new
                {
                    user.Id,
                    user.Email,
                    user.FirstName,
                    user.LastName,
                    user.IsActive,
                    user.CreatedAt,
                    HasSupervisorProfile = user.SupervisorProfile != null
                })
                .ToListAsync();

            return Success(new AdminStaffAdminListDto
            {
                Items = rows.Select(row => new AdminStaffAdminListItemDto
                {
                    UserId = row.Id,
                    Email = row.Email,
                    FirstName = row.FirstName,
                    LastName = row.LastName,
                    IsActive = row.IsActive,
                    CreatedAt = row.CreatedAt,
                    IsSeedAdmin = !string.IsNullOrWhiteSpace(seedAdminEmail) &&
                                  string.Equals(row.Email, seedAdminEmail, StringComparison.OrdinalIgnoreCase),
                    IsCurrentUser = string.Equals(row.Id, adminUserId, StringComparison.Ordinal),
                    HasSupervisorProfile = row.HasSupervisorProfile
                }).ToArray(),
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize)
            });
        }
        catch (Exception)
        {
            return Failure<AdminStaffAdminListDto>(
                AdminStaffRoleError.OperationFailed,
                "staff_list_failed");
        }
    }

    private async Task<AdminStaffRoleResult<AdminStaffRoleDto>> PromoteSupervisorToAdminAsync(
        string adminUserId,
        ApplicationUser user)
    {
        var supervisorProfile = await _supervisors.GetOneAsync(
            profile => profile.UserId == user.Id,
            [profile => profile.User]);

        if (supervisorProfile is not null)
        {
            var assignedProjectsCount = await _projects.GetQueryable()
                .CountAsync(project => project.SupervisorId == supervisorProfile.Id);
            if (assignedProjectsCount > 0)
                return Failure<AdminStaffRoleDto>(
                    AdminStaffRoleError.Conflict,
                    "supervisor_has_assigned_projects");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var removeResult = await _users.RemoveFromRoleAsync(user, CD.SUPERVISOR_ROLE);
        if (!removeResult.Succeeded)
            return Failure<AdminStaffRoleDto>(
                AdminStaffRoleError.OperationFailed,
                "staff_role_update_failed");

        var addResult = await _users.AddToRoleAsync(user, CD.ADMIN_ROLE);
        if (!addResult.Succeeded)
            return Failure<AdminStaffRoleDto>(
                AdminStaffRoleError.OperationFailed,
                "staff_role_update_failed");

        await _users.UpdateSecurityStampAsync(user);
        await RevokeAllRefreshTokensAsync(user.Id);

        await _auditLogs.CreateAsync(new AuditLog
        {
            UserId = adminUserId,
            Action = AdminAuditLogActions.UserPromotedToAdmin,
            EntityName = "ApplicationUser",
            EntityId = user.Id,
            Description = "Role changed from Supervisor to Admin."
        });

        await _auditLogs.CommitAsync();
        await transaction.CommitAsync();

        return Success(await BuildRoleDtoAsync(user, CD.ADMIN_ROLE));
    }

    private async Task<AdminStaffRoleResult<AdminStaffRoleDto>> DemoteAdminToSupervisorAsync(
        string adminUserId,
        ApplicationUser user,
        UpdateStaffRoleDto request)
    {
        var supervisorProfile = await _supervisors.GetOneAsync(
            profile => profile.UserId == user.Id,
            [profile => profile.User]);

        var activeAdminCount = await CountActiveAdminsAsync();
        // user is currently an active admin (inactive was rejected earlier)
        if (activeAdminCount <= 1)
            return Failure<AdminStaffRoleDto>(
                AdminStaffRoleError.Conflict,
                "last_admin_cannot_be_demoted");

        string? profileCreationDescription = null;
        SupervisorProfile? profileToCreate = null;

        if (supervisorProfile is null)
        {
            var validationError = ValidateCreateSupervisorProfile(request.SupervisorProfile, out var normalizedProfile);
            if (validationError is not null)
                return validationError;

            profileToCreate = new SupervisorProfile
            {
                UserId = user.Id,
                Department = normalizedProfile!.Department,
                Specialization = normalizedProfile.Specialization,
                ResearchInterests = normalizedProfile.ResearchInterests,
                MaxProjects = normalizedProfile.MaxProjects
            };
            profileCreationDescription = $"Role changed from Admin to Supervisor. SupervisorProfile created with MaxProjects {normalizedProfile.MaxProjects}.";
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        // Recheck immediately before commit-sensitive writes.
        var activeAdminCountBeforeCommit = await CountActiveAdminsAsync();
        if (activeAdminCountBeforeCommit <= 1)
            return Failure<AdminStaffRoleDto>(
                AdminStaffRoleError.Conflict,
                "last_admin_cannot_be_demoted");

        var removeResult = await _users.RemoveFromRoleAsync(user, CD.ADMIN_ROLE);
        if (!removeResult.Succeeded)
            return Failure<AdminStaffRoleDto>(
                AdminStaffRoleError.OperationFailed,
                "staff_role_update_failed");

        var addResult = await _users.AddToRoleAsync(user, CD.SUPERVISOR_ROLE);
        if (!addResult.Succeeded)
            return Failure<AdminStaffRoleDto>(
                AdminStaffRoleError.OperationFailed,
                "staff_role_update_failed");

        if (profileToCreate is not null)
            await _supervisors.CreateAsync(profileToCreate);

        await _users.UpdateSecurityStampAsync(user);
        await RevokeAllRefreshTokensAsync(user.Id);

        await _auditLogs.CreateAsync(new AuditLog
        {
            UserId = adminUserId,
            Action = AdminAuditLogActions.AdminDemotedToSupervisor,
            EntityName = "ApplicationUser",
            EntityId = user.Id,
            Description = profileCreationDescription ?? "Role changed from Admin to Supervisor."
        });

        await _auditLogs.CommitAsync();
        await transaction.CommitAsync();

        return Success(await BuildRoleDtoAsync(user, CD.SUPERVISOR_ROLE));
    }

    private async Task<int> CountActiveAdminsAsync()
    {
        var adminRoleId = await _roles.GetQueryable()
            .Where(role => role.NormalizedName == CD.ADMIN_ROLE.ToUpperInvariant())
            .Select(role => role.Id)
            .FirstOrDefaultAsync();

        if (adminRoleId is null)
            return 0;

        var adminUserIds = _userRoles.GetQueryable()
            .Where(link => link.RoleId == adminRoleId)
            .Select(link => link.UserId);

        return await _userRepository.GetQueryable()
            .CountAsync(user => adminUserIds.Contains(user.Id) && user.IsActive);
    }

    private async Task RevokeAllRefreshTokensAsync(string userId)
    {
        var activeTokens = await _refreshTokens.GetAllAsync(
            token => token.UserId == userId && token.RevokedAtUtc == null);

        var revokedAt = DateTime.UtcNow;
        foreach (var token in activeTokens)
        {
            token.RevokedAtUtc = revokedAt;
            _refreshTokens.Update(token);
        }
    }

    private async Task<AdminStaffRoleDto> BuildRoleDtoAsync(ApplicationUser user, string role)
    {
        var supervisorProfile = await _supervisors.GetOneAsync(
            profile => profile.UserId == user.Id,
            [profile => profile.User],
            IsTracking: false);

        AdminSupervisorDetailDto? supervisorDto = null;
        if (string.Equals(role, CD.SUPERVISOR_ROLE, StringComparison.Ordinal) && supervisorProfile is not null)
            supervisorDto = await BuildSupervisorDetailAsync(supervisorProfile);

        return new AdminStaffRoleDto
        {
            UserId = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            IsActive = user.IsActive,
            Role = role,
            SupervisorId = supervisorProfile?.Id,
            Supervisor = supervisorDto
        };
    }

    private async Task<AdminSupervisorDetailDto> BuildSupervisorDetailAsync(SupervisorProfile supervisor)
    {
        // Ensure user navigation is available.
        if (supervisor.User is null)
        {
            supervisor = await _supervisors.GetOneAsync(
                item => item.Id == supervisor.Id,
                [item => item.User],
                IsTracking: false) ?? supervisor;
        }

        var assignedProjects = await _projects.GetQueryable()
            .Where(project => project.SupervisorId == supervisor.Id)
            .OrderBy(project => project.Id)
            .Select(project => new AdminSupervisorProjectDto
            {
                ProjectId = project.Id,
                Title = project.Title,
                Status = project.Status,
                TeamId = project.TeamId,
                TeamName = project.Team.Name,
                TeamCode = project.Team.TeamCode
            })
            .ToListAsync();

        return new AdminSupervisorDetailDto
        {
            SupervisorId = supervisor.Id,
            UserId = supervisor.UserId,
            FirstName = supervisor.User.FirstName,
            LastName = supervisor.User.LastName,
            Email = supervisor.User.Email,
            IsActive = supervisor.User.IsActive,
            Department = supervisor.Department,
            Specialization = supervisor.Specialization,
            ResearchInterests = supervisor.ResearchInterests,
            MaxProjects = supervisor.MaxProjects,
            AssignedProjectsCount = assignedProjects.Count,
            AvailableCapacity = Math.Max(0, supervisor.MaxProjects - assignedProjects.Count),
            AssignedProjects = assignedProjects
        };
    }

    private static AdminStaffRoleResult<AdminStaffRoleDto>? ValidateCreateSupervisorProfile(
        CreateSupervisorProfileDto? profile,
        out NormalizedCreateSupervisorProfile? normalized)
    {
        normalized = null;

        if (profile is null)
            return Failure<AdminStaffRoleDto>(
                AdminStaffRoleError.InvalidRequest,
                "supervisor_profile_required");

        if (string.IsNullOrWhiteSpace(profile.Department))
            return Failure<AdminStaffRoleDto>(
                AdminStaffRoleError.InvalidRequest,
                "invalid_supervisor_profile",
                "Department is required.");

        var department = profile.Department.Trim();
        if (department.Length > DepartmentMaxLength)
            return Failure<AdminStaffRoleDto>(
                AdminStaffRoleError.InvalidRequest,
                "invalid_supervisor_profile",
                "Department is too long.");

        if (profile.MaxProjects is null || profile.MaxProjects < 0 || profile.MaxProjects > MaximumProjects)
            return Failure<AdminStaffRoleDto>(
                AdminStaffRoleError.InvalidRequest,
                "invalid_supervisor_profile",
                "MaxProjects must be between 0 and 20.");

        var specialization = NormalizeOptionalText(profile.Specialization, SpecializationMaxLength);
        if (specialization == InvalidTextSentinel)
            return Failure<AdminStaffRoleDto>(
                AdminStaffRoleError.InvalidRequest,
                "invalid_supervisor_profile",
                "Specialization is too long.");

        var researchInterests = NormalizeOptionalText(profile.ResearchInterests, ResearchInterestsMaxLength);
        if (researchInterests == InvalidTextSentinel)
            return Failure<AdminStaffRoleDto>(
                AdminStaffRoleError.InvalidRequest,
                "invalid_supervisor_profile",
                "ResearchInterests is too long.");

        normalized = new NormalizedCreateSupervisorProfile(
            department,
            specialization,
            researchInterests,
            profile.MaxProjects.Value);
        return null;
    }

    private const string InvalidTextSentinel = "\u0000__INVALID__";

    private static string? NormalizeOptionalText(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? InvalidTextSentinel : trimmed;
    }

    private static string? NormalizeRequestedRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role))
            return null;

        var trimmed = role.Trim();
        if (string.Equals(trimmed, CD.ADMIN_ROLE, StringComparison.OrdinalIgnoreCase))
            return CD.ADMIN_ROLE;
        if (string.Equals(trimmed, CD.SUPERVISOR_ROLE, StringComparison.OrdinalIgnoreCase))
            return CD.SUPERVISOR_ROLE;

        return null;
    }

    private static string ContainsPattern(string value)
    {
        var escaped = value.Trim()
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
        return $"%{escaped}%";
    }

    private static AdminStaffRoleResult<T> Success<T>(T value)
        => new(value);

    private static AdminStaffRoleResult<T> Failure<T>(AdminStaffRoleError error, string code, string? message = null)
        => new(default, error, code, message);

    private sealed record NormalizedCreateSupervisorProfile(
        string Department,
        string? Specialization,
        string? ResearchInterests,
        int MaxProjects);
}
