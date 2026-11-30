using Npgsql;
using WorldbuilderScriptorium.Models;

namespace WorldbuilderScriptorium.Services;

public class GroupService
{
    private readonly NpgsqlDataSource _db;

    public GroupService(NpgsqlDataSource db)
    {
        _db = db;
    }

    public async Task<Group> CreateGroup(string groupName, long parentGroupId)
    {
        var group = new Group
        {
            GroupName = groupName,
            ParentGroupId = parentGroupId,
            ProjectId = null,
        };

        const string sql = """
            INSERT INTO "Groups" (group_name, project_id, parent_group_id)
            VALUES (@groupName, @projectId, @parentGroupId)
            RETURNING id;
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("groupName", group.GroupName);
        var projectIdParameter = command.Parameters.Add("projectId", NpgsqlTypes.NpgsqlDbType.Bigint);
        projectIdParameter.Value = (object)group.ProjectId ?? DBNull.Value;
        command.Parameters.AddWithValue("parentGroupId", group.ParentGroupId);
        
        group.Id = (long)(await command.ExecuteScalarAsync())!;

        return group;
    }

    public async Task<List<Group>> GetGroupDescendants(long groupId)
    {
        const string sql = """
            WITH RECURSIVE GroupHierarchy AS (
                SELECT id, group_name, parent_group_id, project_id
                FROM "Groups"
                WHERE parent_group_id = @groupId

                UNION ALL

                SELECT g.id, g.group_name, g.parent_group_id, g.project_id
                FROM "Groups" g INNER JOIN GroupHierarchy gh
                ON g.parent_group_id = gh.id
            )
            SELECT id, group_name, parent_group_id, project_id
            FROM GroupHierarchy;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("groupId", groupId);
        
        return await ReadGroups(command);
    }

    public async Task<List<Group>> GetGroupAncestors(long groupId)
    {
        const string sql = """
            WITH RECURSIVE GroupAncestors AS (
                SELECT id, group_name, parent_group_id, project_id
                FROM "Groups"
                WHERE id = (
                    SELECT parent_group_id
                    FROM "Groups"
                    WHERE id = @groupId
                )

                UNION ALL

                SELECT g.id, g.group_name, g.parent_group_id, g.project_id
                FROM "Groups" g INNER JOIN GroupAncestors ga
                ON g.id = ga.parent_group_id
            )
            SELECT id, group_name, parent_group_id, project_id
            FROM GroupAncestors;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("groupId", groupId);

        return await ReadGroups(command);
    }

    public async Task<List<Group>> GetGroupChildren(long groupId)
    {
        const string sql = """
            SELECT id, group_name, parent_group_id, project_id
            FROM "Groups"
            WHERE parent_group_id = @groupId;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("groupId", groupId);

        return await ReadGroups(command);
    }

    public async Task<Group?> GetGroupParent(long groupId)
    {
        const string sql = """
            SELECT id, group_name, parent_group_id, project_id
            FROM "Groups"
            WHERE id = (
                SELECT parent_group_id
                FROM "Groups"
                WHERE id = @groupId
            );
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("groupId", groupId);

        var groups = await ReadGroups(command);

        return groups.FirstOrDefault();
    }

    public async Task<Group?> GetGroupRoot(long groupId)
    {
        const string sql = """
            WITH RECURSIVE GroupAncestors AS (
                SELECT id, group_name, parent_group_id, project_id
                FROM "Groups"
                WHERE id = @groupId

                UNION ALL

                SELECT g.id, g.group_name, g.parent_group_id, g.project_id
                FROM "Groups" g INNER JOIN GroupAncestors ga
                ON g.id = ga.parent_group_id
            )
            SELECT id, group_name, parent_group_id, project_id
            FROM GroupAncestors
            WHERE parent_group_id IS NULL;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("groupId", groupId);

        var groups = await ReadGroups(command);

        return groups.FirstOrDefault();
    }

    public async Task<Group?> GetProjectHead(long projectId)
    {
        const string sql = """
            SELECT id, group_name, parent_group_id, project_id
            FROM "Groups"
            WHERE project_id = @projectId;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("projectId", projectId);

        var groups = await ReadGroups(command);

        return groups.FirstOrDefault();
    }

    public async Task<List<Group>> GetProjectGroups(long projectId)
    {
        Group? head = await GetProjectHead(projectId);

        if (head == null) return [];

        var groups = await GetGroupDescendants(head.Id);
        groups.Insert(0, head);

        return groups;
    }

    private static async Task<List<Group>> ReadGroups(NpgsqlCommand command)
    {
        await using var reader = await command.ExecuteReaderAsync();

        var groups = new List<Group>();

        while (await reader.ReadAsync())
        {
            groups.Add(new Group
            {
                Id = reader.GetInt64(0),
                GroupName = reader.GetString(1),
                ParentGroupId = reader.IsDBNull(2) ? null : reader.GetInt64(2),
                ProjectId = reader.IsDBNull(3) ? null : reader.GetInt64(3)
            });
        }
        return groups;
    }

    public async Task<bool> SetParent(long groupId, long newParentId)
    {
        if (groupId == newParentId) return false;
        
        List<Group> ancestors = await GetGroupAncestors(newParentId);

        bool createsCycle = ancestors.Any(group => group.Id == groupId);

        if (createsCycle) return false;

        Group? groupRoot = await GetGroupRoot(groupId);
        Group? newParentRoot = await GetGroupRoot(newParentId);

        if (groupRoot == null || newParentRoot == null) return false;

        if (groupRoot.Id != newParentRoot.Id) return false;

        const string sql = """
            UPDATE "Groups"
            SET parent_group_id = @newParentId
            WHERE id = @groupId;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("newParentId", newParentId);
        command.Parameters.AddWithValue("groupId", groupId);

        int rowsAffected = await command.ExecuteNonQueryAsync();

        return rowsAffected > 0;
    }

    public async Task<bool> GroupExists(long groupId)
    {
        const string sql = """
            SELECT EXISTS(
                SELECT 1
                FROM "Groups"
                WHERE id = @groupId
            );
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("groupId", groupId);

        return (bool)(await command.ExecuteScalarAsync());
    }

    public async Task<bool> DeleteGroup(long groupId, long projectId)
    {
        var root = await GetGroupRoot(groupId);
        if (root == null || root.ProjectId != projectId) return false;

        string sql = """
            DELETE FROM "Groups"
            WHERE id = @groupId AND parent_group_id IS NOT NULL;
            """;
        
        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("groupId", groupId);

        int rowsAffected = await command.ExecuteNonQueryAsync();

        return rowsAffected > 0;
    }

    public async Task<bool> RenameGroup(long groupId, long projectId, string newName)
    {
        var root = await GetGroupRoot(groupId);
        if (root == null || root.ProjectId != projectId) return false;

        string sql = """
            UPDATE "Groups"
            SET group_name = @newName
            WHERE id = @groupId;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("newName", newName);
        command.Parameters.AddWithValue("groupId", groupId);

        int rowsAffected = await command.ExecuteNonQueryAsync();

        return rowsAffected > 0;
    }
}