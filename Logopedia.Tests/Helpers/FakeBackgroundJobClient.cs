using Hangfire;
using Hangfire.Common;
using Hangfire.States;

namespace Logopedia.Tests.Helpers;

public sealed class FakeBackgroundJobClient : IBackgroundJobClient
{
    public List<(Job Job, IState State)> EnqueuedJobs { get; } = new();

    public string Create(Job job, IState state)
    {
        EnqueuedJobs.Add((job, state));
        return Guid.NewGuid().ToString();
    }

    public bool ChangeState(string jobId, IState state, string expectedStateName)
        => throw new NotImplementedException();
}
