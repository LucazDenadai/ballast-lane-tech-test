using System.Net;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using TaskBoard.Domain.Users;

namespace TaskBoard.Tasks.Api.Tests.Security;

/// <summary>The exception handler clears the response; the hardening headers must survive on the 500 (#46).</summary>
public sealed class ErrorResponseHeadersTests : IDisposable
{
    private readonly TasksApiFactory _factory = new();
    private readonly User _john = User.Create("john@example.com", "John", "hash", DateTimeOffset.UnixEpoch);

    [Fact]
    public async Task UnhandledError_StillHasSecurityHeaders()
    {
        _factory.Tasks.ListByOwnerAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("database down"));
        using var client = _factory.CreateClientFor(_john);

        using var response = await client.GetAsync(new Uri("/tasks", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
        response.Headers.GetValues("Cross-Origin-Resource-Policy").ShouldBe(["same-origin"]);
        response.Headers.CacheControl?.NoStore.ShouldBe(true);
    }

    public void Dispose() => _factory.Dispose();
}
