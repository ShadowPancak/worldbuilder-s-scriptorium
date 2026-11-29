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

}