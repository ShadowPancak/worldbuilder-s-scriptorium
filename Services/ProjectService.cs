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
}