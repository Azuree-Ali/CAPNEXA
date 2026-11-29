using System.Security.Claims;
using CAPNEXAAPI.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CAPNEXAAPI.Services;

public sealed class SecurityAuditAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _inner = new();
    private readonly ISecurityAuditService _securityAudit;

    public SecurityAuditAuthorizationResultHandler(ISecurityAuditService securityAudit)
    {
        _securityAudit = securityAudit;
    }

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden)
        {
            var actorUserId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                              ?? context.User.FindFirstValue("sub");
            var routeTemplate = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;

            await _securityAudit.RecordAsync(new SecurityAuditEntry
            {
                EventType = SecurityAuditEvents.UnauthorizedResourceAccess,
                Outcome = SecurityAuditOutcomes.Failure,
                ReasonCode = SecurityAuditReasons.RoleAuthorizationFailed,
                ActorUserId = actorUserId,
                ResourceType = SecurityAuditResourceTypes.Endpoint,
                ResourceId = routeTemplate
            });
        }

        await _inner.HandleAsync(next, context, policy, authorizeResult);
    }
}
