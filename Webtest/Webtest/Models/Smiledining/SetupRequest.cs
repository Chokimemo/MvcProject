using System;
using System.Text.Json.Serialization;

public class SetupRequest
{
    [JsonPropertyName("dateTime")]
    public DateTimeOffset DateTime { get; set; }

    [JsonPropertyName("isGetValue")]
    public bool IsGetValue { get; set; }

    [JsonPropertyName("isApi")]
    public bool IsApi { get; set; }
}
