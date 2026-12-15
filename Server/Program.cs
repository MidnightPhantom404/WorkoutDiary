using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Npgsql;
using Server;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.WebHost.UseUrls("http://localhost:5000");

var app = builder.Build();
app.MapControllers();

_ = Task.Run(TcpServer.StartAsync);

app.Run();

public static class TcpServer
{
    const int Port = 9000;

    public static async Task StartAsync()
    {
        var listener = new TcpListener(IPAddress.Any, Port);
        listener.Start();
        Console.WriteLine($"[TCP] порт {Port}");

        while (true)
        {
            var client = await listener.AcceptTcpClientAsync();
            _ = Task.Run(() => Handle(client));
        }
    }

    static async Task Handle(TcpClient client)
    {
        try
        {
            using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };

            var line = await reader.ReadLineAsync();
            TcpResponse resp;
            try
            {
                var req = JsonSerializer.Deserialize<TcpRequest>(line ?? "");
                resp = req?.Type == "WorkoutVolume"
                    ? Volume(req)
                    : TcpResponse.Fail("Неизвестная операция");
            }
            catch (JsonException) { resp = TcpResponse.Fail("Некорректный JSON"); }
            catch (Exception ex) { resp = TcpResponse.Fail("Ошибка сервера: " + ex.Message); }

            await writer.WriteLineAsync(JsonSerializer.Serialize(resp));
        }
        catch { }
        finally { client.Close(); }
    }

    static TcpResponse Volume(TcpRequest req)
    {
        int id = req.Data.GetProperty("exerciseId").GetInt32();
        DateTime from = req.Data.GetProperty("from").GetDateTime().Date;
        DateTime to = req.Data.GetProperty("to").GetDateTime().Date;
        if (id <= 0) return TcpResponse.Fail("Неверный ID упражнения");
        if (to < from) return TcpResponse.Fail("Дата окончания меньше начала");

        using var conn = Db.Open();
        using var chk = new NpgsqlCommand("SELECT name FROM exercises WHERE id=@i", conn);
        chk.Parameters.AddWithValue("@i", id);
        if (chk.ExecuteScalar() is not string name)
            return TcpResponse.Fail("Упражнение не найдено");

        using var cmd = new NpgsqlCommand(
            @"SELECT COUNT(*), COALESCE(SUM(weight*repetitions),0)
              FROM sets WHERE exercise_id=@i AND date BETWEEN @f AND @t", conn);
        cmd.Parameters.AddWithValue("@i", id);
        cmd.Parameters.AddWithValue("@f", from);
        cmd.Parameters.AddWithValue("@t", to);
        using var r = cmd.ExecuteReader();
        r.Read();

        return TcpResponse.Ok(new
        {
            exercise = name,
            setsCount = r.GetInt64(0),
            totalVolume = r.GetDecimal(1)
        });
    }
}