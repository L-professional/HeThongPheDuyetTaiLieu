using System.Text.Json.Serialization;

namespace DocumentService.API.Entities;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DocumentStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Rejected = 3
}
