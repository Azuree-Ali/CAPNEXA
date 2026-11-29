namespace CAPNEXAAPI.Services;

public interface ISecurityAuditService
{
    Task RecordAsync(SecurityAuditEntry entry);
}
