using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using Poc.Api.Services;

namespace Poc.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuditController : ControllerBase
{
    private readonly IAuditService _audit;
    public AuditController(IAuditService audit) => _audit = audit;

    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] int? entityId)
    {
        var logs = await _audit.GetAllAsync(entityId);
        return Ok(logs.Select(l => new
        {
            l.Id,
            l.Action,
            l.EntityType,
            l.EntityId,
            l.Timestamp,
            Snapshot = l.Snapshot?.ToJson()
        }));
    }
}