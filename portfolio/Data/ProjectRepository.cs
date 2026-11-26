using Npgsql;
using NpgsqlTypes;
using portfolio.Models;

namespace portfolio.Data;

public class ProjectRepository(NpgsqlDataSource dataSource)
{
    private readonly NpgsqlDataSource _dataSource = dataSource;

    public async Task<List<Project>> GetAllAsync(long? courseId = null)
    {
        const string sql = """
            SELECT p.project_id, p.course_id, c.course_code, c.course_title, p.title, p.summary, p.video_url, p.repo_url
            FROM portfolio.project p
            JOIN portfolio.course c ON c.course_id = p.course_id
            WHERE (@course_id::bigint IS NULL OR p.course_id = @course_id::bigint)
            ORDER BY p.project_id DESC;
            """;

        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.Add(new NpgsqlParameter<long?>("course_id", NpgsqlDbType.Bigint)
        {
            TypedValue = courseId
        });

        await using var reader = await cmd.ExecuteReaderAsync();
        var projects = new List<Project>();

        while (await reader.ReadAsync())
        {
            projects.Add(new Project
            {
                ProjectId = reader.GetInt64(0),
                CourseId = reader.GetInt64(1),
                CourseCode = reader.GetString(2),
                CourseTitle = reader.GetString(3),
                Title = reader.GetString(4),
                Summary = reader.GetString(5),
                VideoUrl = reader.IsDBNull(6) ? null : reader.GetString(6),
                RepoUrl = reader.IsDBNull(7) ? null : reader.GetString(7)
            });
        }

        return projects;
    }

    public async Task<Project?> GetByIdAsync(long id)
    {
        await using var conn = await _dataSource.OpenConnectionAsync();

        const string sql = """
            SELECT p.project_id, p.course_id, c.course_code, c.course_title, p.title, p.summary, p.video_url, p.repo_url
            FROM portfolio.project p
            JOIN portfolio.course c ON c.course_id = p.course_id
            WHERE p.project_id = @id;
            """;

        Project? project;
        await using (var cmd = new NpgsqlCommand(sql, conn))
        {
            cmd.Parameters.Add(new NpgsqlParameter<long>("id", NpgsqlDbType.Bigint) { TypedValue = id });
            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return null;

            project = new Project
            {
                ProjectId = reader.GetInt64(0),
                CourseId = reader.GetInt64(1),
                CourseCode = reader.GetString(2),
                CourseTitle = reader.GetString(3),
                Title = reader.GetString(4),
                Summary = reader.GetString(5),
                VideoUrl = reader.IsDBNull(6) ? null : reader.GetString(6),
                RepoUrl = reader.IsDBNull(7) ? null : reader.GetString(7)
            };
        }

        const string imgSql = """
            SELECT image_id, project_id, image_url, caption
            FROM portfolio.project_image
            WHERE project_id = @id
            ORDER BY image_id ASC;
            """;

        await using (var imgCmd = new NpgsqlCommand(imgSql, conn))
        {
            imgCmd.Parameters.Add(new NpgsqlParameter<long>("id", NpgsqlDbType.Bigint) { TypedValue = id });
            await using var imgReader = await imgCmd.ExecuteReaderAsync();
            while (await imgReader.ReadAsync())
            {
                project.Images.Add(new ProjectImage
                {
                    ImageId = imgReader.GetInt64(0),
                    ProjectId = imgReader.GetInt64(1),
                    ImageUrl = imgReader.GetString(2),
                    Caption = imgReader.IsDBNull(3) ? null : imgReader.GetString(3)
                });
            }
        }

        return project;
    }

    public async Task<long> CreateWithImagesAsync(ProjectFormViewModel form, IReadOnlyList<string> imageUrls)
    {
        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        try
        {
            const string insertProjectSql = """
                INSERT INTO portfolio.project (course_id, title, summary, video_url, repo_url)
                VALUES (@course_id, @title, @summary, @video_url, @repo_url)
                RETURNING project_id;
                """;

            long newProjectId;
            await using (var cmd = new NpgsqlCommand(insertProjectSql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter<long>("course_id", NpgsqlDbType.Bigint) { TypedValue = form.CourseId });
                cmd.Parameters.AddWithValue("title", form.Title.Trim());
                cmd.Parameters.AddWithValue("summary", form.Summary.Trim());
                cmd.Parameters.AddWithValue("video_url", string.IsNullOrWhiteSpace(form.VideoUrl) ? DBNull.Value : form.VideoUrl.Trim());
                cmd.Parameters.AddWithValue("repo_url", string.IsNullOrWhiteSpace(form.RepoUrl) ? DBNull.Value : form.RepoUrl.Trim());

                var result = await cmd.ExecuteScalarAsync();
                if (result is null or DBNull)
                    throw new InvalidOperationException("Failed to retrieve newly created project_id.");

                newProjectId = Convert.ToInt64(result);
            }

            const string insertImgSql = """
                INSERT INTO portfolio.project_image (project_id, image_url)
                VALUES (@project_id, @image_url);
                """;

            foreach (var url in imageUrls)
            {
                await using var imgCmd = new NpgsqlCommand(insertImgSql, conn, tx);
                imgCmd.Parameters.Add(new NpgsqlParameter<long>("project_id", NpgsqlDbType.Bigint) { TypedValue = newProjectId });
                imgCmd.Parameters.AddWithValue("image_url", url);
                await imgCmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            return newProjectId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task UpdateWithImagesAsync(ProjectFormViewModel form, IReadOnlyList<string> imageUrls)
    {
        await using var conn = await _dataSource.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        try
        {
            const string updateProjectSql = """
                UPDATE portfolio.project
                SET course_id = @course_id, title = @title, summary = @summary, video_url = @video_url, repo_url = @repo_url
                WHERE project_id = @id;
                """;

            await using (var cmd = new NpgsqlCommand(updateProjectSql, conn, tx))
            {
                cmd.Parameters.Add(new NpgsqlParameter<long>("id", NpgsqlDbType.Bigint) { TypedValue = form.ProjectId });
                cmd.Parameters.Add(new NpgsqlParameter<long>("course_id", NpgsqlDbType.Bigint) { TypedValue = form.CourseId });
                cmd.Parameters.AddWithValue("title", form.Title.Trim());
                cmd.Parameters.AddWithValue("summary", form.Summary.Trim());
                cmd.Parameters.AddWithValue("video_url", string.IsNullOrWhiteSpace(form.VideoUrl) ? DBNull.Value : form.VideoUrl.Trim());
                cmd.Parameters.AddWithValue("repo_url", string.IsNullOrWhiteSpace(form.RepoUrl) ? DBNull.Value : form.RepoUrl.Trim());
                await cmd.ExecuteNonQueryAsync();
            }

            if (imageUrls.Count > 0)
            {
                const string deleteImgsSql = "DELETE FROM portfolio.project_image WHERE project_id = @id;";
                await using (var delCmd = new NpgsqlCommand(deleteImgsSql, conn, tx))
                {
                    delCmd.Parameters.Add(new NpgsqlParameter<long>("id", NpgsqlDbType.Bigint) { TypedValue = form.ProjectId });
                    await delCmd.ExecuteNonQueryAsync();
                }

                const string insertImgSql = """
                    INSERT INTO portfolio.project_image (project_id, image_url)
                    VALUES (@project_id, @image_url);
                    """;

                foreach (var url in imageUrls)
                {
                    await using var imgCmd = new NpgsqlCommand(insertImgSql, conn, tx);
                    imgCmd.Parameters.Add(new NpgsqlParameter<long>("project_id", NpgsqlDbType.Bigint) { TypedValue = form.ProjectId });
                    imgCmd.Parameters.AddWithValue("image_url", url);
                    await imgCmd.ExecuteNonQueryAsync();
                }
            }

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task DeleteAsync(long id)
    {
        const string sql = "DELETE FROM portfolio.project WHERE project_id = @id;";
        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.Add(new NpgsqlParameter<long>("id", NpgsqlDbType.Bigint) { TypedValue = id });
        await cmd.ExecuteNonQueryAsync();
    }
}