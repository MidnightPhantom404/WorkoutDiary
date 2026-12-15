using Npgsql;

namespace Server;

public static class Db
{
    public const string Conn =
        "Host=localhost;Port=5432;Database=workout_new;Username=workout_user;Password=workout_pass";

    public static NpgsqlConnection Open()
    {
        var conn = new NpgsqlConnection(Conn);
        conn.Open();
        return conn;
    }
}