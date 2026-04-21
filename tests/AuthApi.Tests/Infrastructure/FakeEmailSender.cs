using System.Collections.Concurrent;
using AuthApi.Services;

namespace AuthApi.Tests.Infrastructure;

public sealed class FakeEmailSender : IEmailSender
{
    public ConcurrentBag<(string Email, string Code)> SentMessages { get; } = new();

    public Task SendVerificationCodeAsync(string email, string code, CancellationToken cancellationToken)
    {
        SentMessages.Add((email, code));
        return Task.CompletedTask;
    }

    public string LatestCodeFor(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var match = SentMessages
            .Where(x => x.Email == normalized)
            .Select(x => x.Code)
            .LastOrDefault()
            ?? throw new InvalidOperationException($"No verification code captured for {email}.");
        return match;
    }
}
