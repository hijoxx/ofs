using Incidents.Application.Ports;
using Incidents.Domain;
using Usine.Kernel.Shared;

namespace Incidents.Application.UseCases;

public sealed class DeclareIncidentUseCase(
    IIncidentDeclarationRepository repository,
    IIncidentTrackers trackers,
    ICurrentDateTimeProvider clock)
    : IUseCase<DeclareIncidentCommand, IncidentOutcome>
{
    private readonly IncidentFiler _filer = new(repository, trackers, clock);

    public async Task<Result<IncidentOutcome>> HandleAsync(DeclareIncidentCommand command, CancellationToken cancellationToken = default)
    {
        IncidentDeclaration? existing = await repository.FindByDeliveryKey(command.Key, cancellationToken);
        if (existing is not null)
        {
            // Même livraison rejouée (retry Teams, double clic) : on reprend là où on en était, sans doublon.
            return await _filer.FileIfReady(existing, cancellationToken);
        }

        IncidentDeclaration declaration = IncidentDeclaration.Declare(
            IncidentId.New(),
            command.Key,
            command.Title,
            command.Description,
            command.Severity,
            command.Category,
            command.ErpObject,
            command.Reporter,
            clock.UtcNow);

        return await _filer.FileIfReady(declaration, cancellationToken);
    }
}
