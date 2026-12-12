using Incidents.Infrastructure;
using Incidents.Teams;
using Microsoft.Agents.Authentication.Msal;
using Microsoft.Agents.Builder;
using Microsoft.Agents.Hosting.AspNetCore;
using Microsoft.Agents.Storage;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// SDK Microsoft 365 Agents : options, état de conversation, identité sortante (réponses vers Teams).
builder.AddAgentDefaults();
builder.AddAgentApplicationOptions();
builder.Services.AddSingleton<IStorage, MemoryStorage>();
builder.Services.AddDefaultMsalAuth(builder.Configuration);
builder.AddAgent<IncidentAgent>();

// Validation des jetons entrants : seul le service de bot de votre tenant peut appeler /api/messages.
builder.AddAgentAuthorization(BotAuthentication.Configure);

// Hexagone : use cases, ports, adapters ADO et ERP.
builder.Services.AddIncidents(builder.Configuration);

WebApplication app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

RouteHandlerBuilder messages = app.MapPost(
    "/api/messages",
    (HttpRequest request, HttpResponse response, IAgentHttpAdapter adapter, IAgent agent, CancellationToken cancellationToken) =>
        adapter.ProcessAsync(request, response, agent, cancellationToken));
if (!app.Environment.IsDevelopment())
{
    messages.RequireAuthorization();
}

app.Run();
