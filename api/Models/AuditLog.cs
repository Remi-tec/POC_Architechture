using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Poc.Api.Models;

public class AuditLog
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public string Action { get; set; } = string.Empty;   // Created, Updated, Deleted
    public string EntityType { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    // Instantané libre de l'entité : c'est là que MongoDB est pertinent (schéma flexible)
    public BsonDocument? Snapshot { get; set; }
}