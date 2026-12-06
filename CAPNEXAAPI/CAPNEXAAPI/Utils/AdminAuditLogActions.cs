namespace CAPNEXAAPI.Utils;

public sealed record AdminAuditLogActionDefinition(string Action, string Group);

public static class AdminAuditLogActions
{
    public const string StudentActivated = "StudentActivated";
    public const string StudentDeactivated = "StudentDeactivated";
    public const string ProposalApproved = "ProposalApproved";
    public const string ProposalRejected = "ProposalRejected";
    public const string SupervisorCapacityUpdated = "SupervisorCapacityUpdated";
    public const string SupervisorAssigned = "SupervisorAssigned";
    public const string SupervisorReassigned = "SupervisorReassigned";
    public const string UserPromotedToAdmin = "UserPromotedToAdmin";
    public const string AdminDemotedToSupervisor = "AdminDemotedToSupervisor";
    public const string StudentProfileUpdated = "StudentProfileUpdated";
    public const string PasswordChanged = "PasswordChanged";
    public const string AcademicProfileCompleted = "AcademicProfileCompleted";
    public const string EmailChangeRequested = "EmailChangeRequested";
    public const string EmailChanged = "EmailChanged";
    public const string TeamCreated = "TeamCreated";
    public const string TeamJoined = "TeamJoined";
    public const string TeamLeft = "TeamLeft";
    public const string ProjectProposalCreated = "ProjectProposalCreated";
    public const string ProjectProposalUpdated = "ProjectProposalUpdated";
    public const string ProjectProposalSubmitted = "ProjectProposalSubmitted";

    private const string AdminGroup = "Admin";
    private const string StudentAccountGroup = "StudentAccount";
    private const string TeamsAndProposalsGroup = "TeamsAndProposals";

    public static IReadOnlyList<AdminAuditLogActionDefinition> All { get; } =
    [
        new(StudentActivated, AdminGroup),
        new(StudentDeactivated, AdminGroup),
        new(ProposalApproved, AdminGroup),
        new(ProposalRejected, AdminGroup),
        new(SupervisorCapacityUpdated, AdminGroup),
        new(SupervisorAssigned, AdminGroup),
        new(SupervisorReassigned, AdminGroup),
        new(UserPromotedToAdmin, AdminGroup),
        new(AdminDemotedToSupervisor, AdminGroup),
        new(StudentProfileUpdated, StudentAccountGroup),
        new(PasswordChanged, StudentAccountGroup),
        new(AcademicProfileCompleted, StudentAccountGroup),
        new(EmailChangeRequested, StudentAccountGroup),
        new(EmailChanged, StudentAccountGroup),
        new(TeamCreated, TeamsAndProposalsGroup),
        new(TeamJoined, TeamsAndProposalsGroup),
        new(TeamLeft, TeamsAndProposalsGroup),
        new(ProjectProposalCreated, TeamsAndProposalsGroup),
        new(ProjectProposalUpdated, TeamsAndProposalsGroup),
        new(ProjectProposalSubmitted, TeamsAndProposalsGroup)
    ];

    private static readonly HashSet<string> KnownActions =
        new(All.Select(item => item.Action), StringComparer.Ordinal);

    public static bool IsKnown(string action) => KnownActions.Contains(action);
}
