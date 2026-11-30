using Npgsql;
using WorldbuilderScriptorium.Models;

namespace WorldbuilderScriptorium.Services;

public class ProjectService
{
    private readonly NpgsqlDataSource _db;

    public ProjectService(NpgsqlDataSource db)
    {
        _db = db;
    }

    public async Task<Project> CreateProject(string name, string? desc, long userId)
    {
        var project = new Project
        {
            ProjectName = name,
            Description = desc,
            UserId = userId,
        };

        await using var connection = await _db.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        try
        {
            const string projectSql = """
                INSERT INTO "Projects" (project_name, description, user_id)
                VALUES (@name, @desc, @userId)
                RETURNING id;
                """;

            await using var projectCommand = new NpgsqlCommand(projectSql, connection, transaction);

            projectCommand.Parameters.AddWithValue("name", project.ProjectName);
            var descriptionParameter = projectCommand.Parameters.Add("desc", NpgsqlTypes.NpgsqlDbType.Varchar);
            descriptionParameter.Value = (object?)project.Description ?? DBNull.Value;
            projectCommand.Parameters.AddWithValue("userId", project.UserId);

            project.Id = (long)(await projectCommand.ExecuteScalarAsync()!);

            const string groupSql = """
                INSERT INTO "Groups" (group_name, parent_group_id, project_id, is_default)
                VALUES (@groupName, NULL, @projectId, TRUE)
                """;

            await using var groupCommand = new NpgsqlCommand(groupSql, connection, transaction);

            groupCommand.Parameters.AddWithValue("groupName", project.ProjectName);
            groupCommand.Parameters.AddWithValue("projectId", project.Id);

            await groupCommand.ExecuteNonQueryAsync();

            await transaction.CommitAsync();

            return project;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<Project?> GetProject(long projectId, long userId)
    {
        const string sql = """
            SELECT id, project_name, description, user_id
            FROM "Projects"
            WHERE user_id = @userId AND id = @projectId;
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("projectId", projectId);
        command.Parameters.AddWithValue("userId", userId);

        var projects =  await ReadProjects(command);

        return projects.FirstOrDefault();
    }

    public async Task<bool> DeleteProject(long projectId, long userId)
    {
        const string sql = """
            DELETE FROM "Projects"
            WHERE id = @projectId AND user_id = @userId;
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("projectId", projectId);
        command.Parameters.AddWithValue("userId", userId);

        int rowsAffected = await command.ExecuteNonQueryAsync();

        return rowsAffected > 0;
    }

    public async Task<List<Project>> GetProjectsByUser(long userId)
    {
        const string sql = """
            SELECT id, project_name, description, user_id
            FROM "Projects"
            WHERE user_id = @userId
            ORDER BY created_at DESC;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("userId", userId);

        return await ReadProjects(command);
    }

    private static async Task<List<Project>> ReadProjects(NpgsqlCommand command)
    {
        await using var reader = await command.ExecuteReaderAsync();

        var projects = new List<Project>();

        while (await reader.ReadAsync())
        {
            projects.Add(new Project
            {
                Id = reader.GetInt64(0),
                ProjectName = reader.GetString(1),
                Description = reader.IsDBNull(2) ? null : reader.GetString(2),
                UserId = reader.GetInt64(3)
            });
        }
        return projects;
    }

    public async Task<bool> UserOwnsProject(long projectId, long userId)
    {
        const string sql = """
            SELECT EXISTS(
                SELECT 1
                FROM "Projects"
                WHERE id = @projectId AND user_id = @userId
            );
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("projectId", projectId);
        command.Parameters.AddWithValue("userId", userId);

        return (bool)(await command.ExecuteScalarAsync())!;
    }
}