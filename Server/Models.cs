using System.Text.Json.Serialization;

namespace Server;

public class Exercise
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class WorkoutSet
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    public string ExerciseName { get; set; } = "";
    public DateTime Date { get; set; }
    public int Repetitions { get; set; }
    public decimal Weight { get; set; }
}

public class TcpRequest
{
    [JsonPropertyName("type")] public string Type { get; set; } = "";
    [JsonPropertyName("data")] public System.Text.Json.JsonElement Data { get; set; }
}

public class TcpResponse
{
    [JsonPropertyName("success")] public bool Success { get; set; }
    [JsonPropertyName("data")] public object? Data { get; set; }
    [JsonPropertyName("error")] public string? Error { get; set; }

    public static TcpResponse Ok(object data) => new() { Success = true, Data = data };
    public static TcpResponse Fail(string error) => new() { Success = false, Error = error };
}