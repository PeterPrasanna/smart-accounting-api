
using Microsoft.AspNetCore.Mvc;

namespace Accounting.Api.Controllers;

[ApiController]
[Route("api/v1/status")]
public class StatusController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            application = "Smart Accounting API",
            version = "1.0.0",
            status = "running",
            timestamp = DateTime.UtcNow
        });
    }
}
