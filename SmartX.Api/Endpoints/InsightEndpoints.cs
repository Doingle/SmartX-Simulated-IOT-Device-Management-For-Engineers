namespace SmartX.Api.Endpoints;

using SmartX.Api.Contracts;
using SmartX.Api.Realtime;
using SmartX.Api.Services;
using SmartX.Core.Analysis;

/// <summary>
/// provides extension methods for mapping insight, suggestion, and action search HTTP endpoints
/// </summary>
public static class InsightEndpoints
{
    #region Methods

    //------------------------------
    // this method maps insight HTTP endpoint routes to the web application
    public static IEndpointRouteBuilder MapInsightEndpoints(this IEndpointRouteBuilder app)
    {

        // POST /api/insights/searches
        app.MapPost("/api/insights/searches", async (SearchLogRequestDto request, InsightsEngine engine, LiveNotifier notifier, CancellationToken ct) =>
        {
            ActionObservation? observation = engine.ResolveSearch(request.Query);
            if (observation == null)
            {
                return Results.BadRequest(new { error = "search text must be at least two characters" });
            }

            await engine.RecordAsync(observation, ct);
            notifier.RequestRecheck();
            return Results.Accepted(null, new SearchLoggedDto
            {
                Token = observation.Token,
                Label = observation.Label
            });
        });

        // GET /api/insights/suggestions
        app.MapGet("/api/insights/suggestions", (InsightsEngine engine) =>
        {
            return Results.Ok(engine.BuildInsights());
        });

        // GET /api/insights/patterns
        app.MapGet("/api/insights/patterns", (int? take, InsightsEngine engine) =>
        {
            int limit = take.HasValue ? Math.Min(Math.Max(1, take.Value), 50) : 10;
            return Results.Ok(engine.GetTopPatterns(limit));
        });

        return app;

    }

    #endregion
}
//------------------------------EOF------------------------------\\
