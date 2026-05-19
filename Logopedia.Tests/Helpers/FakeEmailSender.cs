using Logopedia.Core.Common;
using Logopedia.Infrastructure.Services.Email;

namespace Logopedia.Tests.Helpers;

public sealed class FakeEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = new();
    public bool ShouldFail { get; set; }

    public Task<Result> SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        if (ShouldFail)
            return Task.FromResult(Result.Failure(ErrorType.Conflict, "fake failure"));

        Sent.Add(message);
        return Task.FromResult(Result.Success());
    }
}
