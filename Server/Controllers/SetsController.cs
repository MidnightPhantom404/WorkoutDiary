using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Server.Controllers;

[ApiController]
[Route("api/sets")]
public class SetsController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        try
        {
            var list = new List<WorkoutSet>();
            using var conn = Db.Open();
            var sql = @"SELECT s.id, s.exercise_id, e.name, s.date, s.repetitions, s.weight
                        FROM sets s JOIN exercises e ON e.id = s.exercise_id
                        ORDER BY s.date DESC, s.id DESC";
            using var cmd = new NpgsqlCommand(sql, conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(new WorkoutSet
                {
                    Id = r.GetInt32(0),
                    ExerciseId = r.GetInt32(1),
                    ExerciseName = r.GetString(2),
                    Date = r.GetDateTime(3),
                    Repetitions = r.GetInt32(4),
                    Weight = r.GetDecimal(5)
                });
            return Ok(list);
        }
        catch (Exception ex) { return StatusCode(500, new { error = "БД: " + ex.Message }); }
    }

    [HttpPost]
    public IActionResult Post([FromBody] WorkoutSet dto)
    {
        if (dto == null || dto.ExerciseId <= 0 || dto.Repetitions <= 0 || dto.Weight < 0)
            return BadRequest(new { error = "Некорректные данные" });
        if (dto.Date == default) dto.Date = DateTime.Today;

        try
        {
            using var conn = Db.Open();
            using (var chk = new NpgsqlCommand("SELECT 1 FROM exercises WHERE id=@i", conn))
            {
                chk.Parameters.AddWithValue("@i", dto.ExerciseId);
                if (chk.ExecuteScalar() == null)
                    return NotFound(new { error = "Упражнение не найдено" });
            }

            using var cmd = new NpgsqlCommand(
                @"INSERT INTO sets(exercise_id, date, repetitions, weight)
                  VALUES(@e,@d,@r,@w) RETURNING id", conn);
            cmd.Parameters.AddWithValue("@e", dto.ExerciseId);
            cmd.Parameters.AddWithValue("@d", dto.Date.Date);
            cmd.Parameters.AddWithValue("@r", dto.Repetitions);
            cmd.Parameters.AddWithValue("@w", dto.Weight);
            dto.Id = Convert.ToInt32(cmd.ExecuteScalar());
            return Created($"/api/sets/{dto.Id}", dto);
        }
        catch (Exception ex) { return StatusCode(500, new { error = "БД: " + ex.Message }); }
    }
}