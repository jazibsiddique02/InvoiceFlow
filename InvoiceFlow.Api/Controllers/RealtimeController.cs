using InvoiceFlow.Api.Extensions;
using InvoiceFlow.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class RealtimeController(IRealtimeNegotiator negotiator) : ControllerBase
{
    // POST /api/realtime/negotiate  →  { url, accessToken }
    [HttpPost("negotiate")]
    public async Task<ActionResult<RealtimeConnectionInfo>> Negotiate()
    {
        return Ok(await negotiator.NegotiateAsync(User.GetUserId()));
    }
}