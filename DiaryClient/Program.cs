using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

const string Http = "http://localhost:5000";
var http = new HttpClient { BaseAddress = new Uri(Http), Timeout = TimeSpan.FromSeconds(10) };

while (true)
{
    Console.WriteLine("""

    === Дневник тренировок ===
     1. Добавить упражнение (POST /api/exercises)
     2. Показать упражнения  (GET  /api/exercises)
     3. Записать подход      (POST /api/sets)
     4. Показать подходы     (GET  /api/sets)
     5. Объём тренировок     (TCP  WorkoutVolume)
     0. Выход
    """);
    Console.Write("Выбор: ");
    var c = Console.ReadLine()?.Trim();

    try
    {
        switch (c)
        {
            case "1": await AddExercise(); break;
            case "2": await ListExercises(); break;
            case "3": await AddSet(); break;
            case "4": await ListSets(); break;
            case "5": await WorkoutVolume(); break;
            case "0": return;
            default: Console.WriteLine("Нет такого пункта"); break;
        }
    }
    catch (HttpRequestException ex) { Console.WriteLine($"[HTTP] Сервер недоступен: {ex.Message}"); }
    catch (TaskCanceledException) { Console.WriteLine("[HTTP] Таймаут запроса"); }
    catch (SocketException ex) { Console.WriteLine($"[TCP] Нет соединения: {ex.Message}"); }
    catch (IOException ex) { Console.WriteLine($"[TCP] Обмен прерван: {ex.Message}"); }
    catch (Exception ex) { Console.WriteLine($"[Ошибка] {ex.Message}"); }
}

int ReadInt(string p) { Console.Write(p); return int.TryParse(Console.ReadLine(), out var v) ? v : throw new FormatException("Нужно число"); }
decimal ReadDec(string p) { Console.Write(p); return decimal.TryParse(Console.ReadLine(), out var v) ? v : throw new FormatException("Нужно число"); }
DateTime ReadDate(string p)
{
    Console.Write(p);
    var s = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(s)) return DateTime.Today;
    return DateTime.TryParse(s, out var d) ? d : throw new FormatException("Неверная дата");
}

async Task AddExercise()
{
    Console.Write("Название: ");
    var name = Console.ReadLine()?.Trim() ?? "";
    if (name.Length == 0) { Console.WriteLine("Пустое название"); return; }

    var resp = await http.PostAsJsonAsync("/api/exercises", new { name });
    if (resp.IsSuccessStatusCode)
    {
        var e = await resp.Content.ReadFromJsonAsync<Exercise>();
        Console.WriteLine($"Создано: id={e?.Id} {e?.Name}");
    }
    else Console.WriteLine($"Ошибка {(int)resp.StatusCode}: {await resp.Content.ReadAsStringAsync()}");
}

async Task ListExercises()
{
    var list = await http.GetFromJsonAsync<List<Exercise>>("/api/exercises");
    if (list is null || list.Count == 0) { Console.WriteLine("Пусто"); return; }
    foreach (var e in list) Console.WriteLine($"{e.Id,3}  {e.Name}");
}

async Task AddSet()
{
    await ListExercises();
    var exId = ReadInt("ID упражнения: ");
    var date = ReadDate("Дата (yyyy-MM-dd, Enter=сегодня): ");
    var reps = ReadInt("Повторения: ");
    var weight = ReadDec("Вес: ");

    var resp = await http.PostAsJsonAsync("/api/sets",
        new { exerciseId = exId, date, repetitions = reps, weight });
    if (resp.IsSuccessStatusCode)
    {
        var s = await resp.Content.ReadFromJsonAsync<WorkoutSet>();
        Console.WriteLine($"Сохранено: id={s?.Id}");
    }
    else Console.WriteLine($"Ошибка {(int)resp.StatusCode}: {await resp.Content.ReadAsStringAsync()}");
}

async Task ListSets()
{
    var list = await http.GetFromJsonAsync<List<WorkoutSet>>("/api/sets");
    if (list is null || list.Count == 0) { Console.WriteLine("Пусто"); return; }

    Console.WriteLine("ID  Дата        Упражнение       Повт  Вес    Объём");
    foreach (var x in list)
        Console.WriteLine($"{x.Id,-3} {x.Date:yyyy-MM-dd} {x.ExerciseName,-16} {x.Repetitions,-5} {x.Weight,-6} {x.Weight * x.Repetitions}");
}

async Task WorkoutVolume()
{
    var id = ReadInt("ID упражнения: ");
    var from = ReadDate("Начало (yyyy-MM-dd): ");
    var to = ReadDate("Конец (yyyy-MM-dd): ");

    using var client = new TcpClient();
    await client.ConnectAsync("localhost", 9000);
    using var stream = client.GetStream();

    var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
    var reader = new StreamReader(stream, Encoding.UTF8);

    var packet = new TcpRequest
    {
        Type = "WorkoutVolume",
        Data = new { exerciseId = id, from, to }
    };
    await writer.WriteLineAsync(JsonSerializer.Serialize(packet));

    var readTask = reader.ReadLineAsync();
    if (await Task.WhenAny(readTask, Task.Delay(10000)) != readTask)
        throw new TimeoutException("Нет ответа от TCP-сервера");

    var line = await readTask;
    var resp = JsonSerializer.Deserialize<TcpResponse<VolumeData>>(line!);
    if (resp is null || !resp.Success)
    {
        Console.WriteLine("Ошибка: " + resp?.Error);
        return;
    }
    Console.WriteLine($"{resp.Data!.Exercise}: подходов={resp.Data.SetsCount}, объём={resp.Data.TotalVolume} кг");
}

class Exercise { public int Id { get; set; } public string Name { get; set; } = ""; }

class WorkoutSet
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    public string ExerciseName { get; set; } = "";
    public DateTime Date { get; set; }
    public int Repetitions { get; set; }
    public decimal Weight { get; set; }
}

class TcpRequest
{
    [JsonPropertyName("type")] public string Type { get; set; } = "";
    [JsonPropertyName("data")] public object Data { get; set; } = new();
}

class TcpResponse<T>
{
    [JsonPropertyName("success")] public bool Success { get; set; }
    [JsonPropertyName("data")] public T? Data { get; set; }
    [JsonPropertyName("error")] public string? Error { get; set; }
}

class VolumeData
{
    [JsonPropertyName("exercise")] public string Exercise { get; set; } = "";
    [JsonPropertyName("setsCount")] public long SetsCount { get; set; }
    [JsonPropertyName("totalVolume")] public decimal TotalVolume { get; set; }
}