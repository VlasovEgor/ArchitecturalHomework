using System.Text.Json.Serialization;

namespace ArchitecturalHomework;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderStatus
{
    Pending,
    Reserved,
    Paid,
    Shipped,
    Failed,
    Compensated
}