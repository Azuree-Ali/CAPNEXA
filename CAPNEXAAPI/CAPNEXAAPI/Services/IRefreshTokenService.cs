namespace CAPNEXAAPI.Services;

public interface IRefreshTokenService
{
    Task<string> IssueAsync(string userId, string? jwtId = null);
    Task<RefreshOperationResult> RefreshAsync(string rawToken);
    Task RevokeAllAsync(string userId);
}
