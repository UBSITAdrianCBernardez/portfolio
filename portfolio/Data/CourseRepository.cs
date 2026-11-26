using Npgsql;
using NpgsqlTypes;
using portfolio.Models;

namespace portfolio.Data;

public class CourseRepository(NpgsqlDataSource dataSource)
{
    private readonly NpgsqlDataSource _dataSource = dataSource;

    public async Task<List<Course>> GetAllAsync()
    {
        const string sql = """
            SELECT c.course_id, c.course_code, c.course_title, c.term_taken, COUNT(p.project_id)
            FROM portfolio.course c
            LEFT JOIN portfolio.project p ON p.course_id = c.course_id
            GROUP BY c.course_id, c.course_code, c.course_title, c.term_taken
            ORDER BY c.course_code;
            """;

        await using var cmd = _dataSource.CreateCommand(sql);
        await using var reader = await cmd.ExecuteReaderAsync();
        var list = new List<Course>();

        while (await reader.ReadAsync())
        {
            list.Add(new Course
            {
                CourseId = reader.GetInt64(0),
                CourseCode = reader.GetString(1),
                CourseTitle = reader.GetString(2),
                TermTaken = reader.GetString(3),
                ProjectCount = Convert.ToInt32(reader.GetInt64(4))
            });
        }

        return list;
    }

    public async Task<Course?> GetByIdAsync(long id)
    {
        const string sql = """
            SELECT course_id, course_code, course_title, term_taken
            FROM portfolio.course
            WHERE course_id = @id;
            """;

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.Add(new NpgsqlParameter<long>("id", NpgsqlDbType.Bigint) { TypedValue = id });

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new Course
        {
            CourseId = reader.GetInt64(0),
            CourseCode = reader.GetString(1),
            CourseTitle = reader.GetString(2),
            TermTaken = reader.GetString(3)
        };
    }

    public async Task AddAsync(Course course)
    {
        const string sql = """
            INSERT INTO portfolio.course (course_code, course_title, term_taken)
            VALUES (@code, @title, @term);
            """;

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("code", (course.CourseCode ?? string.Empty).Trim().ToUpperInvariant());
        cmd.Parameters.AddWithValue("title", (course.CourseTitle ?? string.Empty).Trim());
        cmd.Parameters.AddWithValue("term", (course.TermTaken ?? string.Empty).Trim());
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdateAsync(Course course)
    {
        const string sql = """
            UPDATE portfolio.course
            SET course_code = @code, course_title = @title, term_taken = @term
            WHERE course_id = @id;
            """;

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.Add(new NpgsqlParameter<long>("id", NpgsqlDbType.Bigint) { TypedValue = course.CourseId });
        cmd.Parameters.AddWithValue("code", (course.CourseCode ?? string.Empty).Trim().ToUpperInvariant());
        cmd.Parameters.AddWithValue("title", (course.CourseTitle ?? string.Empty).Trim());
        cmd.Parameters.AddWithValue("term", (course.TermTaken ?? string.Empty).Trim());
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.course WHERE course_id = @id;";
        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.Add(new NpgsqlParameter<long>("id", NpgsqlDbType.Bigint) { TypedValue = id });
        await cmd.ExecuteNonQueryAsync();
    }
}