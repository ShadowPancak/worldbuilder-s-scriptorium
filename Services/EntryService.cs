using Npgsql;
using WorldbuilderScriptorium.Models;

namespace WorldbuilderScriptorium.Services;

public class EntryService
{
    private readonly NpgsqlDataSource _db;

    public EntryService(NpgsqlDataSource db)
    {
        _db = db;
    }

    public async Task<Entry> CreateEntry(string entryName, long groupId, long projectId)
    {
        var entry = new Entry
        {
            EntryName = entryName,
            Content = "",
            GroupId = groupId,
        };

        string sql = """
            WITH RECURSIVE GroupHierarchy AS (
                SELECT id, parent_group_id, project_id
                FROM "Groups"
                WHERE id = @groupId

                UNION ALL

                SELECT g.id, g.parent_group_id, g.project_id
                FROM "Groups" g
                INNER JOIN GroupHierarchy gh
                    ON g.id = gh.parent_group_id
            )
            INSERT INTO "Entries" (entry_name, group_id, content)
            SELECT @entryName, @groupId, @content
            WHERE EXISTS (
                SELECT 1
                FROM GroupHierarchy
                WHERE project_id = @projectId
            )
            RETURNING id;
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("entryName", entryName);
        command.Parameters.AddWithValue("groupId", groupId);
        command.Parameters.AddWithValue("projectId", projectId);
        command.Parameters.AddWithValue("content", entry.Content);

        var result = await command.ExecuteScalarAsync();

        if (result == null)
            throw new Exception("Group not found in project.");

        entry.Id = (long)result;

        return entry;
    }


    public async Task<List<Entry>> GetGroupEntries(long groupId, long projectId)
    {
        string sql = """
            WITH RECURSIVE GroupHierarchy AS (
                SELECT g.id, g.parent_group_id, g.project_id
                FROM "Groups" g
                WHERE g.id = @groupId

                UNION ALL

                SELECT g.id, g.parent_group_id, g.project_id
                FROM "Groups" g
                INNER JOIN GroupHierarchy gh
                ON g.id = gh.parent_group_id
            )
            SELECT e.id, e.entry_name, e.group_id, e.content
            FROM "Entries" e
            WHERE e.group_id = @groupId AND EXISTS (
                SELECT 1
                FROM GroupHierarchy
                WHERE project_id = @projectId
            );
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("groupId", groupId);
        command.Parameters.AddWithValue("projectId", projectId);

        var entries = new List<Entry>();

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var entry = new Entry
            {
                Id = reader.GetInt64(0),
                EntryName = reader.GetString(1),
                GroupId = reader.GetInt64(2),
                Content = reader.IsDBNull(3) ? "" : reader.GetString(3)
            };
            entries.Add(entry);
        }

        return entries;
    }

    public async Task<Entry?> GetEntry(long entryId, long projectId)
    {
        string sql = """
            WITH RECURSIVE GroupHierarchy AS (
                SELECT g.id, g.parent_group_id, g.project_id
                FROM "Groups" g
                INNER JOIN "Entries" e ON e.group_id = g.id
                WHERE e.id = @entryId

                UNION ALL

                SELECT g.id, g.parent_group_id, g.project_id
                FROM "Groups" g
                INNER JOIN GroupHierarchy gh
                ON g.id = gh.parent_group_id
            )
            SELECT e.id, e.entry_name, e.group_id, e.content
            FROM "Entries" e
            WHERE e.id = @entryId AND EXISTS (
                SELECT 1
                FROM GroupHierarchy
                WHERE project_id = @projectId
            );
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("entryId", entryId);
        command.Parameters.AddWithValue("projectId", projectId);

        await using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            var entry = new Entry
            {
                Id = reader.GetInt64(0),
                EntryName = reader.GetString(1),
                GroupId = reader.GetInt64(2),
                Content = reader.IsDBNull(3) ? "" : reader.GetString(3)
            };
            return entry;
        }
        return null;
    }

    public async Task<bool> UpdateEntry(long entryId, long projectId, string entryName, string content)
    {
        string sql = """
            WITH RECURSIVE GroupHierarchy AS (
                SELECT g.id, g.parent_group_id, g.project_id
                FROM "Groups" g
                INNER JOIN "Entries" e ON e.group_id = g.id
                WHERE e.id = @entryId

                UNION ALL

                SELECT g.id, g.parent_group_id, g.project_id
                FROM "Groups" g
                INNER JOIN GroupHierarchy gh
                ON g.id = gh.parent_group_id
            )
            UPDATE "Entries"
            SET entry_name = @entryName, content = @content
            WHERE id = @entryId
            AND EXISTS (
                SELECT 1
                FROM GroupHierarchy
                WHERE project_id = @projectId
            );
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("entryId", entryId);
        command.Parameters.AddWithValue("projectId", projectId);
        command.Parameters.AddWithValue("entryName", entryName);
        command.Parameters.AddWithValue("content", content);

        int rowsAffected = await command.ExecuteNonQueryAsync();

        return rowsAffected > 0;
    }

    public async Task<bool> DeleteEntry(long entryId, long projectId)
    {
        string sql = """
            WITH RECURSIVE GroupHierarchy AS (
                SELECT g.id, g.parent_group_id, g.project_id
                FROM "Groups" g
                INNER JOIN "Entries" e ON e.group_id = g.id
                WHERE e.id = @entryId

                UNION ALL

                SELECT g.id, g.parent_group_id, g.project_id
                FROM "Groups" g
                INNER JOIN GroupHierarchy gh
                ON g.id = gh.parent_group_id
            )
            DELETE FROM "Entries"
            WHERE id = @entryId
            AND EXISTS (
                SELECT 1
                FROM GroupHierarchy
                WHERE project_id = @projectId
            );
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("entryId", entryId);
        command.Parameters.AddWithValue("projectId", projectId);

        int rowsAffected = await command.ExecuteNonQueryAsync();

        return rowsAffected > 0;
    }
}