using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Server.Controllers;

[ApiController]
[Route("api/exercises")]
public class ExercisesController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        try
        {
            var list = new List<Exercise>();
            using var conn = Db.Open();
            using var cmd = new NpgsqlCommand("SELECT id, name FROM exercises ORDER BY name", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(new Exercise { Id = r.GetInt32(0), Name = r.GetString(1) });
            return Ok(list);
        }
        catch (Exception ex) { return StatusCode(500, new { error = "БД: " + ex.Message }); }
    }

    [HttpPost]
    public IActionResult Post([FromBody] Exercise dto)
    {
        if (dto == null || string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { error = "Название обязательно" });

        try
        {
            using var conn = Db.Open();
            using var cmd = new NpgsqlCommand(
                "INSERT INTO exercises(name) VALUES(@n) RETURNING id", conn);
            cmd.Parameters.AddWithValue("@n", dto.Name.Trim());
            var id = Convert.ToInt32(cmd.ExecuteScalar());
            return Created($"/api/exercises/{id}", new Exercise { Id = id, Name = dto.Name.Trim() });
        }
        catch (PostgresException pex) when (pex.SqlState == "23505")
        {
            return Conflict(new { error = "Уже есть такое упражнение" });
        }
        catch (Exception ex) { return StatusCode(500, new { error = "БД: " + ex.Message }); }
    }
}