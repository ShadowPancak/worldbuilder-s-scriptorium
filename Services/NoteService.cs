using Npgsql;
using WorldbuilderScriptorium.Models;

namespace WorldbuilderScriptorium.Services;

public class NoteService
{
    private readonly NpgsqlDataSource _db;

    public NoteService(NpgsqlDataSource db)
    {
        _db = db;
    }

    public async Task<Note> CreateNote(string content, long userId, long? projectId)
    {
        var note = new Note
        {
            Content = content,
            UserId = userId,
            ProjectId = projectId,
        };

        const string sql = """
            INSERT INTO "Notes" (content, user_id, project_id)
            VALUES (@content, @userId, @projectId)
            RETURNING id;
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("content", note.Content);
        command.Parameters.AddWithValue("userId", note.UserId);
        var projectIdParameter = command.Parameters.Add("projectId", NpgsqlTypes.NpgsqlDbType.Bigint);
        projectIdParameter.Value = (object?)note.ProjectId ?? DBNull.Value;

        note.Id = (long)(await command.ExecuteScalarAsync())!;

        return note;
    }

    public async Task<List<Note>> GetNotesByUser(long userId)
    {
        const string sql = """
            SELECT id, content, user_id, project_id
            FROM "Notes"
            WHERE user_id = @userId;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("userId", userId);

        return await ReadNotes(command);
    }

    public async Task<List<Note>> GetUnassignedNotesByUser(long userId)
    {
        const string sql = """
            SELECT id, content, user_id, project_id
            FROM "Notes"
            WHERE user_id = @userId AND project_id IS NULL;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("userId", userId);

        return await ReadNotes(command);
    }

    public async Task<List<Note>> GetNotesByProject(long projectId, long userId)
    {
        const string ownershipSql = """
            SELECT EXISTS (
            SELECT 1
            FROM "Projects"
            WHERE id = @projectId
              AND user_id = @userId
            );
            """;

        await using var ownershipCommand = _db.CreateCommand(ownershipSql);
        ownershipCommand.Parameters.AddWithValue("projectId", projectId);
        ownershipCommand.Parameters.AddWithValue("userId", userId);

        bool ownsProject = (bool)(await ownershipCommand.ExecuteScalarAsync())!;

        if (!ownsProject)
        {
            return null;
        }

        const string sql = """
            SELECT id, content, user_id, project_id
            FROM "Notes"
            WHERE project_id = @projectId;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("projectId", projectId);

        return await ReadNotes(command);
    }

    private static async Task<List<Note>> ReadNotes(NpgsqlCommand command)
    {
        await using var reader = await command.ExecuteReaderAsync();

        var notes = new List<Note>();

        while (await reader.ReadAsync())
        {
            notes.Add(new Note
            {
                Id = reader.GetInt64(0),
                Content = reader.GetString(1),
                UserId = reader.GetInt64(2),
                ProjectId = reader.IsDBNull(3) ? null : reader.GetInt64(3)
            });
        }
        return notes;
    }

    public async Task<bool> DeleteNote(long noteId, long userId)
    {
        const string sql = """
            DELETE FROM "Notes"
            WHERE Id = @noteId AND user_id = @userId;
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("noteId", noteId);
        command.Parameters.AddWithValue("userId", userId);

        int rowsAffected = await command.ExecuteNonQueryAsync();

        return rowsAffected > 0;
    }
}