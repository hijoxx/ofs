using System.Net;
using System.Text;

namespace Incidents.Infrastructure.UnitTests;

/// <summary>Faux serveur HTTP : enregistre chaque requête et rejoue des réponses préparées, dans l'ordre.</summary>
internal sealed class RecordingHttpMessageHandler(params (HttpStatusCode Status, string Json)[] responses) : HttpMessageHandler
{
    private readonly Queue<(HttpStatusCode Status, string Json)> _responses = new(responses);

    public List<(HttpRequestMessage Request, string Body)> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((request, body));
        (HttpStatusCode status, string json) = _responses.Dequeue();
        return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }
}
