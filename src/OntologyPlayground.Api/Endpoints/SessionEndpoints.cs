using System.Globalization;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http.HttpResults;
using OntologyPlayground.Api.Contracts;
using OntologyPlayground.Application.Pipeline;
using OntologyPlayground.Application.Sessions;
using OntologyPlayground.Application.UseCases;

namespace OntologyPlayground.Api.Endpoints;

/// <summary>Session endpoints: create from a sample, stream pipeline events, read schema and ontology.</summary>
public static class SessionEndpoints
{
    private const string RetryAfterSeconds = "5";

    /// <summary>Maps the <c>/api/sessions</c> endpoints.</summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <returns>The same route builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapSessionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var sessions = endpoints.MapGroup($"{ApiFallbackEndpoints.ApiPrefix}/sessions");
        sessions.MapPost("/", CreateAsync);
        sessions.MapGet("/{sessionId}/events", EventsAsync);
        sessions.MapGet("/{sessionId}/schema", SchemaAsync);
        sessions.MapGet("/{sessionId}/ontology", OntologyAsync);
        return endpoints;
    }

    private static async Task<IResult> CreateAsync(
        CreateSessionRequest request,
        CreateSessionFromSample createSession,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var result = await createSession.ExecuteAsync(request.SampleId, cancellationToken);
        switch (result.Status)
        {
            case CreateSessionStatus.Created when result.SessionId is { } sessionId:
                return TypedResults.Accepted(
                    $"{ApiFallbackEndpoints.ApiPrefix}/sessions/{sessionId.Value}/events",
                    new CreateSessionResponse(sessionId.Value));
            case CreateSessionStatus.UnknownSample:
                return TypedResults.Problem(title: "Unknown sample.", detail: $"No sample with id '{request.SampleId}'.", statusCode: StatusCodes.Status400BadRequest);
            default:
                context.Response.Headers.RetryAfter = RetryAfterSeconds;
                return TypedResults.Problem(title: "Too many sessions are being prepared. Try again shortly.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    private static async Task<IResult> EventsAsync(string sessionId, StreamSessionEvents streamEvents, CancellationToken cancellationToken)
    {
        if (!SessionId.TryParse(sessionId, out var id))
        {
            return SessionNotFound();
        }

        var events = await streamEvents.ExecuteAsync(id, cancellationToken);
        return events is null
            ? SessionNotFound()
            : TypedResults.ServerSentEvents(ToSseItems(events, cancellationToken));
    }

    private static async Task<IResult> SchemaAsync(string sessionId, GetSessionSchema getSchema, CancellationToken cancellationToken)
    {
        if (!SessionId.TryParse(sessionId, out var id))
        {
            return SessionNotFound();
        }

        var result = await getSchema.ExecuteAsync(id, cancellationToken);
        return ToResult(result, SchemaDto.From);
    }

    private static async Task<IResult> OntologyAsync(string sessionId, GetSessionOntology getOntology, CancellationToken cancellationToken)
    {
        if (!SessionId.TryParse(sessionId, out var id))
        {
            return SessionNotFound();
        }

        var result = await getOntology.ExecuteAsync(id, cancellationToken);
        return ToResult(result, OntologyDto.From);
    }

    private static IResult ToResult<T, TDto>(SessionQueryResult<T> result, Func<T, TDto> map)
        where T : class => result switch
        {
            { Status: SessionQueryStatus.Found, Value: { } value } => TypedResults.Ok(map(value)),
            { Status: SessionQueryStatus.NotReady } => TypedResults.Problem(
                title: "The pipeline has not produced this artifact yet.",
                statusCode: StatusCodes.Status409Conflict),
            { Status: SessionQueryStatus.Failed } => TypedResults.Problem(
                title: "The pipeline failed for this session. See its events for the reason.",
                statusCode: StatusCodes.Status422UnprocessableEntity),
            _ => SessionNotFound(),
        };

    private static ProblemHttpResult SessionNotFound() =>
        TypedResults.Problem(title: "Session not found or expired.", statusCode: StatusCodes.Status404NotFound);

    private static async IAsyncEnumerable<SseItem<PipelineEventDto>> ToSseItems(
        IAsyncEnumerable<PipelineEvent> events,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var pipelineEvent in events.WithCancellation(cancellationToken))
        {
            var dto = PipelineEventDto.From(pipelineEvent);
            yield return new SseItem<PipelineEventDto>(dto, dto.Type)
            {
                EventId = pipelineEvent.Sequence.ToString(CultureInfo.InvariantCulture),
            };
        }
    }
}
