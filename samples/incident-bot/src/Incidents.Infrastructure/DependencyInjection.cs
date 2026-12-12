using Azure.Identity;
using Incidents.Application.Ports;
using Incidents.Application.UseCases;
using Incidents.Domain;
using Incidents.Infrastructure.AzureDevOps;
using Incidents.Infrastructure.Erp;
using Incidents.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Usine.Kernel.Shared;

namespace Incidents.Infrastructure;

public sealed class ApproversOptions
{
    public const string SectionName = "Incidents:Approvers";

    public string[] AzureDevOps { get; init; } = [];
    public string[] Erp { get; init; } = [];
}

public sealed class SystemClock(TimeProvider time) : ICurrentDateTimeProvider
{
    public DateTimeOffset UtcNow => time.GetUtcNow();
}

public sealed class IncidentTrackers(IEnumerable<IIncidentTracker> trackers) : IIncidentTrackers
{
    private readonly IReadOnlyDictionary<TargetSystem, IIncidentTracker> _bySystem = trackers.ToDictionary(t => t.System);

    public IIncidentTracker For(TargetSystem system) => _bySystem[system];
}

/// <summary>Liste d'approbateurs lue en configuration ; en production, un groupe Entra ID.</summary>
public sealed class ConfiguredApproverRoster(IOptions<ApproversOptions> options) : IApproverRosterProvider
{
    public Task<ApproverRoster> Current(CancellationToken cancellationToken) => Task.FromResult(ApproverRoster.Create(
        new Dictionary<TargetSystem, IReadOnlyCollection<string>>
        {
            [TargetSystem.AzureDevOps] = options.Value.AzureDevOps,
            [TargetSystem.Erp] = options.Value.Erp,
        }));
}

public static class DependencyInjection
{
    public static IServiceCollection AddIncidents(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<AzureDevOpsOptions>().Bind(configuration.GetSection(AzureDevOpsOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<ErpOptions>().Bind(configuration.GetSection(ErpOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<ApproversOptions>().Bind(configuration.GetSection(ApproversOptions.SectionName));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ICurrentDateTimeProvider, SystemClock>();
        services.AddSingleton<IIncidentDeclarationRepository, InMemoryIncidentDeclarationRepository>();
        services.AddSingleton<IApproverRosterProvider, ConfiguredApproverRoster>();
        services.AddSingleton<IAzureDevOpsTokenSource>(_ => new AzureCredentialTokenSource(new DefaultAzureCredential()));

        services.AddHttpClient<AzureDevOpsIncidentTracker>().AddStandardResilienceHandler();
        services.AddHttpClient<ErpIncidentTracker>((sp, http) => http.BaseAddress = sp.GetRequiredService<IOptions<ErpOptions>>().Value.BaseUrl)
            .AddStandardResilienceHandler();
        services.AddTransient<IIncidentTracker>(sp => sp.GetRequiredService<AzureDevOpsIncidentTracker>());
        services.AddTransient<IIncidentTracker>(sp => sp.GetRequiredService<ErpIncidentTracker>());
        services.AddTransient<IIncidentTrackers, IncidentTrackers>();

        services.AddTransient<IUseCase<DeclareIncidentCommand, IncidentOutcome>, DeclareIncidentUseCase>();
        services.AddTransient<IUseCase<ConfirmIncidentCommand, IncidentOutcome>, ConfirmIncidentUseCase>();
        return services;
    }
}
