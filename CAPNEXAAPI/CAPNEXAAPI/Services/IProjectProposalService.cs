using CAPNEXAAPI.DTOs.Request;
using CAPNEXAAPI.DTOs.Response;

namespace CAPNEXAAPI.Services;

public interface IProjectProposalService
{
    Task<ProjectProposalResult<IReadOnlyList<ProjectProposalDto>>> GetMineAsync(string userId);
    Task<IReadOnlyList<SupervisorOptionDto>> GetSupervisorsAsync();
    Task<ProjectProposalResult<ProjectProposalDto>> CreateAsync(string userId, CreateProjectProposalDto request);
    Task<ProjectProposalResult<ProjectProposalDto>> UpdateAsync(string userId, int projectId, CreateProjectProposalDto request);
    Task<ProjectProposalResult<ProjectProposalDto>> SubmitAsync(string userId, int projectId, int supervisorId);
    Task<IReadOnlyList<ProjectProposalDto>> GetAssignedAsync(string userId);
    Task<ProjectProposalResult<ProjectProposalDto>> AcceptAsync(string userId, int projectId);
    Task<ProjectProposalResult<ProjectProposalDto>> RejectAsync(string userId, int projectId, string reason);
}

public enum ProjectProposalError
{
    None,
    ProfileRequired,
    AccountDisabled,
    TeamRequired,
    NotTeamLeader,
    ActiveProposalExists,
    ProposalNotFound,
    ProposalNotEditable,
    ProposalNotReady,
    SupervisorNotFound,
    SupervisorAtCapacity,
    ProposalNotAssigned,
    InvalidDecision
}

public sealed record ProjectProposalResult<T>(T? Value, ProjectProposalError Error = ProjectProposalError.None)
{
    public bool Succeeded => Error == ProjectProposalError.None;
}
