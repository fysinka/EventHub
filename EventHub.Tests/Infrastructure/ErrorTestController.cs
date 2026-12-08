using Microsoft.AspNetCore.Mvc;

namespace EventHub.Tests.Infrastructure;

// This application part is registered only with the isolated test host.
[Route("__tests/errors")]
public sealed class ErrorTestController : ControllerBase
{
    internal const string DiagnosticMarker = "INTERNAL_EXCEPTION_TEST_MARKER";

    [Route("exception")]
    public IActionResult Throw() => throw new InvalidOperationException(DiagnosticMarker);

    [HttpGet("bad-request")]
    public IActionResult EmptyBadRequest() => BadRequest();

    [HttpGet("json")]
    public IActionResult JsonError() => BadRequest(new { message = "Existing JSON response" });
}
