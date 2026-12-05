using TEC.Core.Common.Results;
using TEC.Core.Exceptions;
using TEC.Core.Responses;

namespace TEC.Core.Tests.Responses;

public class ApiResponseTimeProviderTests
{
    private static readonly DateTimeOffset Fixed = new(2026, 11, 24, 12, 30, 0, TimeSpan.Zero);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static readonly FixedTimeProvider Clock = new(Fixed);

    [Test]
    public async Task Ok_UsesInjectedClock()
    {
        await Assert.That(ApiResponse.Ok("ok", Clock).Timestamp).IsEqualTo(Fixed);
        await Assert.That(ApiResponse<int>.Ok(1, "ok", Clock).Timestamp).IsEqualTo(Fixed);
    }

    [Test]
    public async Task Created_UsesInjectedClockAndKeepsShape()
    {
        var response = ApiResponse<int>.Created(7, null, Clock);

        await Assert.That(response.Timestamp).IsEqualTo(Fixed);
        await Assert.That(response.StatusCode).IsEqualTo(201);
        await Assert.That(response.Success).IsTrue();
        await Assert.That(response.Data).IsEqualTo(7);
    }

    [Test]
    public async Task FromResult_Success_And_Failure_UseInjectedClock()
    {
        var ok = ApiResponse<int>.FromResult(Result.Success(1), "ok", Clock);
        var fail = ApiResponse<int>.FromResult(Result.Failure<int>(Error.NotFound("X", "Não achei.")), null, Clock);
        var okNoData = ApiResponse.FromResult(Result.Success(), null, Clock);
        var failNoData = ApiResponse.FromResult(Result.Failure(Error.Conflict("X", "Conflito.")), null, Clock);

        await Assert.That(ok.Timestamp).IsEqualTo(Fixed);
        await Assert.That(fail.Timestamp).IsEqualTo(Fixed);
        await Assert.That(fail.StatusCode).IsEqualTo(404);
        await Assert.That(okNoData.Timestamp).IsEqualTo(Fixed);
        await Assert.That(failNoData.StatusCode).IsEqualTo(409);
        await Assert.That(failNoData.Timestamp).IsEqualTo(Fixed);
    }

    [Test]
    public async Task FromException_UsesInjectedClock_WithoutExposingMessage()
    {
        var response = ApiResponse.FromException(new InvalidOperationException("segredo"), "trace-1", Clock);
        var generic = ApiResponse<int>.FromException(new InvalidOperationException("segredo"), null, Clock);

        await Assert.That(response.Timestamp).IsEqualTo(Fixed);
        await Assert.That(response.TraceId).IsEqualTo("trace-1");
        await Assert.That(response.StatusCode).IsEqualTo(500);
        await Assert.That(response.Message).DoesNotContain("segredo");
        await Assert.That(generic.Timestamp).IsEqualTo(Fixed);
    }

    [Test]
    public async Task NullTimeProvider_IsRejected()
    {
        await Assert.That(() => ApiResponse.Ok("x", null!)).Throws<ArgumentNullException>();
        await Assert.That(() => ApiResponse<int>.Created(1, null, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => ApiResponse.FromResult(Result.Success(), null, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => ApiResponse.FromException(new Exception(), null, null!)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task ExistingOverloads_KeepUsingSystemClock()
    {
        var before = DateTimeOffset.UtcNow;
        var response = ApiResponse.Ok();
        var after = DateTimeOffset.UtcNow;

        await Assert.That(response.Timestamp >= before && response.Timestamp <= after).IsTrue();
    }
}
