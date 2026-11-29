namespace CAPNEXAAPI.Utils;

public static class SecurityAuditEvents
{
    public const string AccountRegistered = "AccountRegistered";
    public const string EmailConfirmationSucceeded = "EmailConfirmationSucceeded";
    public const string EmailConfirmationFailed = "EmailConfirmationFailed";
    public const string LoginSucceeded = "LoginSucceeded";
    public const string LoginFailed = "LoginFailed";
    public const string DisabledAccountLoginAttempt = "DisabledAccountLoginAttempt";
    public const string GoogleLoginSucceeded = "GoogleLoginSucceeded";
    public const string GoogleLoginFailed = "GoogleLoginFailed";
    public const string GitHubLoginSucceeded = "GitHubLoginSucceeded";
    public const string GitHubLoginFailed = "GitHubLoginFailed";
    public const string TokenRefreshFailed = "TokenRefreshFailed";
    public const string UnauthorizedResourceAccess = "UnauthorizedResourceAccess";
    public const string PasswordChangeFailed = "PasswordChangeFailed";
    public const string EmailChangeConfirmationFailed = "EmailChangeConfirmationFailed";

    public static readonly string[] All =
    [
        AccountRegistered,
        EmailConfirmationSucceeded,
        EmailConfirmationFailed,
        LoginSucceeded,
        LoginFailed,
        DisabledAccountLoginAttempt,
        GoogleLoginSucceeded,
        GoogleLoginFailed,
        GitHubLoginSucceeded,
        GitHubLoginFailed,
        TokenRefreshFailed,
        UnauthorizedResourceAccess,
        PasswordChangeFailed,
        EmailChangeConfirmationFailed
    ];

    public static string ProviderLoginEvent(string provider, bool succeeded)
        => string.Equals(provider, SecurityAuditProviders.Google, StringComparison.Ordinal)
            ? succeeded ? GoogleLoginSucceeded : GoogleLoginFailed
            : succeeded ? GitHubLoginSucceeded : GitHubLoginFailed;
}

public static class SecurityAuditOutcomes
{
    public const string Success = "Success";
    public const string Failure = "Failure";

    public static readonly string[] All = [Success, Failure];
}

public static class SecurityAuditProviders
{
    public const string Password = "Password";
    public const string Google = "Google";
    public const string GitHub = "GitHub";

    public static readonly string[] All = [Password, Google, GitHub];
}

public static class SecurityAuditResourceTypes
{
    public const string Endpoint = "Endpoint";
    public const string Project = "Project";
    public const string Account = "Account";
}

public static class SecurityAuditReasons
{
    public const string InvalidCredentials = "invalid_credentials";
    public const string EmailUnconfirmed = "email_unconfirmed";
    public const string AccountDisabled = "account_disabled";
    public const string InvalidProviderId = "invalid_provider_id";
    public const string EmailRequired = "email_required";
    public const string EmailUnverified = "email_unverified";
    public const string EmailConflict = "email_conflict";
    public const string ExternalAccountCreateFailed = "external_account_create_failed";
    public const string RemoteFailure = "remote_failure";
    public const string GitHubProfileFailed = "github_profile_failed";
    public const string MissingParams = "missing_params";
    public const string UserNotFound = "user_not_found";
    public const string InvalidToken = "invalid_token";
    public const string TokenNotFound = "token_not_found";
    public const string TokenExpired = "expired";
    public const string TokenRevoked = "revoked";
    public const string TokenReused = "token_reused";
    public const string UserInactive = "user_inactive";
    public const string CurrentPasswordRequired = "current_password_required";
    public const string CurrentPasswordIncorrect = "current_password_incorrect";
    public const string PasswordPolicyFailed = "password_policy_failed";
    public const string EmailChangeTokenInvalid = "token_invalid";
    public const string EmailInUse = "email_in_use";
    public const string EmailChangeFailed = "email_change_failed";
    public const string TeamLeaderRequired = "team_leader_required";
    public const string RoleAuthorizationFailed = "role_authorization_failed";
}
