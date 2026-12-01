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
            INSERT INTO "Entries" (entry_name, group_id)
            SELECT @entryName, @groupId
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

        var result = await command.ExecuteScalarAsync();

        if (result == null)
            throw new Exception("Group not found in project.");

        entry.Id = (long)result;

        return entry;
    }
}