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

    public async Task<Group> CreateGroup(string groupName, long userId, long? projectId, long? parentGroupId)
    {
        bool isHead = parentGroupId == null;

        var group = new Group
        {
            GroupName = groupName,
            ProjectId = projectId,
            ParentGroupId = null,
        };

        if (isHead)
        {
            group.ProjectId = null;
            group.ParentGroupId = parentGroupId;

            projectId = null;
        }
        else
            parentGroupId = null;

        const string sql = """
            INSERT INTO "Groups" (group_name, project_id, parent_group_id)
            VALUES (@groupName, @projectId, @parent_group_id)
            RETURNING id;
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("groupName", group.GroupName);
        var projectIdParameter = command.Parameters.Add("projectId", NpgsqlTypes.NpgsqlDbType.Bigint);
        projectIdParameter.Value = (object)group.ProjectId ?? DBNull.Value;
        var parentGroupIdParameter = command.Parameters.Add("parentGroupId", NpgsqlTypes.NpgsqlDbType.Bigint);
        parentGroupIdParameter.Value = (object)group.ParentGroupId ?? DBNull.Value;
        
        group.Id = (long)(await command.ExecuteScalarAsync()!);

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

        return groupList.FirstOrDefault();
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
                ON g.id = ga.parent_id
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
        List<Group> ancestors = GetGroupAncestors(newParentId);

        bool createsCycle = ancestors.Any(group => group.Id = groupId);

        if (createsCycle || !await GroupExists(newParentId)) return false;

        Group? groupRoot = await GetGroupRoot(groupId);
        Group? newParentRoot = await GetGroupRoot(newParentId);

        if (groupRoot == null || newParentRoot == null) return false;

        if (groupRoot != newParentRoot) return false;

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
                WHERE id = @group_id
            );
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("groupId", groupId);

        return (bool)(await command.ExecuteScalarAsync());
    }
}