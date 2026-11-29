using CAPNEXAAPI.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CAPNEXAAPI.Tests;

public sealed class RecordingSecurityAuditService : ISecurityAuditService
{
    public List<SecurityAuditEntry> Entries { get; } = [];

    public Task RecordAsync(SecurityAuditEntry entry)
    {
        Entries.Add(entry);
        return Task.CompletedTask;
    }
}

public sealed class CapturingLogger<T> : ILogger<T>
{
    public List<string> Messages { get; } = [];

    public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
        => Messages.Add(formatter(state, exception));

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();
        public void Dispose() { }
    }
}

/// <summary>
/// Simulates an unavailable audit store. The exception message is a sensitive
/// sentinel so tests can prove it never leaks into business results or logs.
/// </summary>
public sealed class ThrowingServiceScopeFactory : IServiceScopeFactory
{
    public const string SecretMessage = "secret-value-should-not-be-logged";

    public IServiceScope CreateScope() => new ThrowingScope();

    private sealed class ThrowingScope : IServiceScope
    {
        public IServiceProvider ServiceProvider { get; } = new ThrowingProvider();
        public void Dispose() { }
    }

    private sealed class ThrowingProvider : IServiceProvider
    {
        public object? GetService(Type serviceType)
            => throw new InvalidOperationException(SecretMessage);
    }
}
