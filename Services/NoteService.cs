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
            SELECT n.id, n.content, n.user_id, n.project_id, p.project_name
            FROM "Notes" n LEFT JOIN "Projects" p ON
            n.project_id = p.id
            WHERE n.user_id = @userId;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("userId", userId);

        return await ReadNotes(command);
    }

    public async Task<List<Note>> GetUnassignedNotesByUser(long userId)
    {
        const string sql = """
            SELECT n.id, n.content, n.user_id, n.project_id, p.project_name
            FROM "Notes" n LEFT JOIN "Projects" p
            ON n.project_id = p.id
            WHERE n.user_id = @userId AND n.project_id IS NULL;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("userId", userId);

        return await ReadNotes(command);
    }

    public async Task<List<Note>> GetNotesByProject(long projectId, long userId)
    {
        const string sql = """
            SELECT n.id, n.content, n.user_id, n.project_id, p.project_name
            FROM "Notes" n LEFT JOIN "Projects" p
            ON n.project_id = p.id
            WHERE n.user_id = @userId AND n.project_id = @projectId;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("projectId", projectId);
        command.Parameters.AddWithValue("userId", userId);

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
                ProjectId = reader.IsDBNull(3) ? null : reader.GetInt64(3),
                ProjectName = reader.IsDBNull(4) ? null : reader.GetString(4)
            });
        }
        return notes;
    }

    public async Task<bool> DeleteNote(long noteId, long userId)
    {
        const string sql = """
            DELETE FROM "Notes"
            WHERE Id = @noteId AND UserId = @userId;
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("noteId", noteId);
        command.Parameters.AddWithValue("userId", userId);

        int rowsAffected = await command.ExecuteNonQueryAsync();

        return rowsAffected > 0;
    }

    public async Task<bool> UserOwnsNote(long noteId, long userId)
    {
        const string sql = """
            SELECT EXISTS(
                SELECT 1
                FROM "Notes"
                WHERE note_id = @noteId AND user_id = @userId
            );
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("noteId", noteId);
        command.Parameters.AddWithValue("userId", userId);

        return (bool)(await command.ExecuteScalarAsync());
    }
}