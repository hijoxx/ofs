using Incidents.Application.Ports;
using Incidents.Domain;
using Usine.Kernel.Shared;

namespace Incidents.Application.UnitTests;

internal sealed class FakeClock : ICurrentDateTimeProvider
{
    public DateTimeOffset UtcNow { get; } = new(2026, 12, 12, 9, 0, 0, TimeSpan.Zero);
}

/// <summary>Source de vérité simulée : idempotente sur la clé, peut tomber en panne.</summary>
internal sealed class FakeIncidentTracker(TargetSystem system) : IIncidentTracker
{
    private readonly Dictionary<string, ExternalReference> _byKey = [];

    public TargetSystem System => system;
    public bool IsDown { get; set; }
    public int Calls { get; private set; }
    public IReadOnlyCollection<ExternalReference> Created => _byKey.Values;

    public Task<Result<ExternalReference>> File(IncidentFiling filing, CancellationToken cancellationToken)
    {
        Calls++;
        if (IsDown)
        {
            return Task.FromResult(Result.Failure<ExternalReference>(IncidentErrors.FilingFailed));
        }

        if (!_byKey.TryGetValue(filing.Key.Value, out ExternalReference? reference))
        {
            string id = $"{system}-{_byKey.Count + 1}";
            reference = new ExternalReference(system, id, new Uri($"https://example.test/{id}"));
            _byKey[filing.Key.Value] = reference;
        }

        return Task.FromResult(Result.Success(reference));
    }
}

internal sealed class FakeTrackers(params IIncidentTracker[] trackers) : IIncidentTrackers
{
    public IIncidentTracker For(TargetSystem system) => trackers.Single(t => t.System == system);
}

internal sealed class FakeRoster(ApproverRoster roster) : IApproverRosterProvider
{
    public Task<ApproverRoster> Current(CancellationToken cancellationToken) => Task.FromResult(roster);
}
