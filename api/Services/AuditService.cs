using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using Poc.Api.Models;

namespace Poc.Api.Services;

public interface IAuditService
{
    Task LogAsync(string action, string entityType, int entityId, object? snapshot = null);
    Task<List<AuditLog>> GetAllAsync(int? entityId = null);
}

public class AuditService : IAuditService
{
    private readonly IMongoCollection<AuditLog> _logs;

    public AuditService(IConfiguration config)
    {
        var client = new MongoClient(config.GetConnectionString("Mongo"));
        var db = client.GetDatabase(config["Mongo:Database"]);
        _logs = db.GetCollection<AuditLog>("auditLogs");
    }

    public async Task LogAsync(string action, string entityType, int entityId, object? snapshot = null)
    {
        var log = new AuditLog
        {
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Snapshot = snapshot is null ? null : snapshot.ToBsonDocument(snapshot.GetType())
        };
        await _logs.InsertOneAsync(log);
    }

    public async Task<List<AuditLog>> GetAllAsync(int? entityId = null)
    {
        var filter = entityId is null
            ? Builders<AuditLog>.Filter.Empty
            : Builders<AuditLog>.Filter.Eq(l => l.EntityId, entityId.Value);

        return await _logs.Find(filter)
            .SortByDescending(l => l.Timestamp)
            .ToListAsync();
    }
}