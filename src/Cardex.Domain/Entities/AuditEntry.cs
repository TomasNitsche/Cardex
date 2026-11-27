namespace Cardex.Domain.Entities;

public sealed class AuditEntry
{
    public Guid Id { get; set; }
    public Guid? RequestId { get; set; }
    public DateTime At { get; set; }
    public Guid? UserId { get; set; }
    public string UserName { get; set; } = "";
    public string Action { get; set; } = "";
    public string? Detail { get; set; }
}
