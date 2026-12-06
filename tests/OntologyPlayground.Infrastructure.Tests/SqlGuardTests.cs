using OntologyPlayground.Application.Ports;
using OntologyPlayground.Infrastructure.Sqlite;
using OntologyPlayground.Infrastructure.Tests.Fixtures;
using OntologyPlayground.Tests.Shared;

namespace OntologyPlayground.Infrastructure.Tests;

/// <summary>The SQL guard: one statement, only SELECT on allowed tables and functions, a timeout and a row limit.</summary>
public sealed class SqlGuardTests
{
    private static readonly string Chinook = RepositoryPaths.SampleDatabase(SampleDatabases.Chinook);
    private static readonly GuardPolicy Policy = new(["Track", "Genre"], TimeSpan.FromSeconds(2), 500);
    private readonly SqliteGuardedExecutor _guard = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Runs_a_select_on_allowed_tables()
    {
        var result = await _guard.ExecuteAsync(Chinook, "SELECT g.Name, COUNT(*) AS tracks, ROUND(AVG(t.Milliseconds) / 1000.0, 1) FROM Track t JOIN Genre g ON g.GenreId = t.GenreId GROUP BY g.Name ORDER BY tracks DESC LIMIT 2", Policy, Token);

        result.Succeeded.ShouldBeTrue();
        result.Columns.ShouldBe(["Name", "tracks", "ROUND(AVG(t.Milliseconds) / 1000.0, 1)"]);
        result.Rows[0][0].ShouldBe("Rock");
        result.Rows[0][1].ShouldBe(1297L);
        result.Rows[0][2].ShouldBeOfType<double>();
    }

    [Theory]
    [InlineData("SELECT 1; DROP TABLE Track", GuardErrorKind.MultipleStatements)]
    [InlineData("SELECT 1; SELECT 2", GuardErrorKind.MultipleStatements)]
    [InlineData("SELECT Title FROM Album", GuardErrorKind.NotAllowed)]
    [InlineData("SELECT load_extension('x')", GuardErrorKind.NotAllowed)]
    [InlineData("SELECT random()", GuardErrorKind.NotAllowed)]
    [InlineData("PRAGMA table_info(Track)", GuardErrorKind.NotAllowed)]
    [InlineData("ATTACH DATABASE 'other.db' AS other", GuardErrorKind.NotAllowed)]
    [InlineData("DELETE FROM Track", GuardErrorKind.NotAllowed)]
    [InlineData("UPDATE Track SET Name = 'x'", GuardErrorKind.NotAllowed)]
    [InlineData("WITH RECURSIVE n(x) AS (SELECT 1 UNION ALL SELECT x + 1 FROM n) SELECT x FROM n", GuardErrorKind.NotAllowed)]
    [InlineData("SELECT Nope FROM Track", GuardErrorKind.Invalid)]
    [InlineData("-- nothing", GuardErrorKind.Invalid)]
    public async Task Refuses_what_is_not_one_reading_query(string sql, GuardErrorKind kind)
    {
        var result = await _guard.ExecuteAsync(Chinook, sql, Policy, Token);

        result.Succeeded.ShouldBeFalse();
        result.Error.ShouldBe(kind);
        result.Message.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Explains_which_table_or_function_was_denied()
    {
        var table = await _guard.ExecuteAsync(Chinook, "SELECT Title FROM Album", Policy, Token);
        var function = await _guard.ExecuteAsync(Chinook, "SELECT random()", Policy, Token);

        table.Message.ShouldBe("The query reads Album, which it may not use.");
        table.Decisions.ShouldContain(decision => decision.Action == "READ" && decision.Target == "Album.Title" && !decision.Allowed);
        function.Message.ShouldBe("The function random is not allowed.");
    }

    [Fact]
    public async Task Accepts_a_trailing_comment()
    {
        (await _guard.ExecuteAsync(Chinook, "SELECT COUNT(*) FROM Track -- all tracks\n/* done */", Policy, Token)).Succeeded.ShouldBeTrue();
    }

    [Fact]
    public async Task Stops_at_the_timeout_and_cuts_rows_at_the_limit()
    {
        var slow = await _guard.ExecuteAsync(Chinook, "SELECT COUNT(*) FROM Track a, Track b, Track c", Policy with { Timeout = TimeSpan.FromMilliseconds(50) }, Token);
        var many = await _guard.ExecuteAsync(Chinook, "SELECT TrackId FROM Track", Policy with { MaxRows = 10 }, Token);

        slow.Error.ShouldBe(GuardErrorKind.Timeout);
        slow.Message.ShouldNotBeNull().ShouldContain("ran longer");
        many.Rows.Count.ShouldBe(10);
        many.Truncated.ShouldBeTrue();
    }

    [Fact]
    public async Task Streams_rows_with_their_columns_and_throws_when_refused()
    {
        var rows = await _guard.StreamAsync(Chinook, "SELECT GenreId, Name FROM Genre ORDER BY GenreId", Policy, Token).ToListAsync(Token);

        rows.Count.ShouldBe(25);
        rows[0].Columns.ShouldBe(["GenreId", "Name"]);
        rows[0].Values.ShouldBe([1L, "Rock"]);
        var refused = await Should.ThrowAsync<GuardRejectedException>(() => _guard.StreamAsync(Chinook, "SELECT 1; SELECT 2", Policy, Token).ToListAsync(Token).AsTask());
        refused.Kind.ShouldBe(GuardErrorKind.MultipleStatements);
    }
}
