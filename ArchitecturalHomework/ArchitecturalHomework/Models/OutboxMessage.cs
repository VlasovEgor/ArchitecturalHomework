namespace ArchitecturalHomework.Outbox;

public class OutboxMessage
{   
    public Guid Id { get; set; }
    public string Payload  { get; set; } = string.Empty;
    public DateTimeOffset OccuredOn { get; set; }
    public DateTimeOffset? ProcessedOn { get; set; }
}