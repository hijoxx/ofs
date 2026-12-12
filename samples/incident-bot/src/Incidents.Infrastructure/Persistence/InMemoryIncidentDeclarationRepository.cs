using System.Collections.Concurrent;
using Incidents.Application.Ports;
using Incidents.Domain;

namespace Incidents.Infrastructure.Persistence;

/// <summary>
/// Stocke des snapshots (aller-retour domaine → snapshot → domaine, comme les fakes WOW).
/// En production : EF Core + PostgreSQL ou SQLite selon le profil (serveur / poste).
/// </summary>
public sealed class InMemoryIncidentDeclarationRepository : IIncidentDeclarationRepository
{
    private readonly ConcurrentDictionary<Guid, IncidentDeclarationSnapshot> _snapshots = new();

    public Task<IncidentDeclaration?> FindByDeliveryKey(DeliveryKey key, CancellationToken cancellationToken)
    {
        IncidentDeclarationSnapshot? snapshot = _snapshots.Values.FirstOrDefault(s => s.DeliveryKey == key.Value);
        return Task.FromResult(snapshot is null ? null : IncidentDeclaration.FromSnapshot(snapshot));
    }

    public Task<IncidentDeclaration?> GetById(IncidentId id, CancellationToken cancellationToken) =>
        Task.FromResult(_snapshots.TryGetValue(id.Value, out IncidentDeclarationSnapshot? snapshot)
            ? IncidentDeclaration.FromSnapshot(snapshot)
            : null);

    public Task Save(IncidentDeclaration declaration, CancellationToken cancellationToken)
    {
        IncidentDeclarationSnapshot snapshot = declaration.ToSnapshot();
        _snapshots[snapshot.Id] = snapshot;
        declaration.ClearDomainEvents();
        return Task.CompletedTask;
    }

    public IReadOnlyCollection<IncidentDeclarationSnapshot> Snapshots => [.. _snapshots.Values];
}
