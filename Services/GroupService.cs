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
}