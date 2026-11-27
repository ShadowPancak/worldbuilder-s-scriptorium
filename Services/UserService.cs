using Npgsql;
using Microsoft.AspNetCore.Identity;
using WorldbuilderScriptorium.Models;

namespace WorldbuilderScriptorium.Services;

public class UserService
{
    private readonly NpgsqlDataSource _db;
    private readonly PasswordHasher<User> _passwordHasher;

    public UserService(NpgsqlDataSource db)
    {
        _db = db;
        _passwordHasher = new PasswordHasher<User>();
    }

    public async Task<User> CreateUser(string username, string email, string password, bool receiveEmails)
    {
        var user = new User
        {
            Username = username,
            Email = email,
            ReceiveEmails = receiveEmails
        };

        user.HashedPassword = _passwordHasher.HashPassword(user, password);

        const string sql = """
            INSERT INTO "Users" (username, email, hashed_password, receive_emails)
            VALUES (@username, @email, @hashedPassword, @receiveEmails)
            RETURNING id;
            """;

        await using var command = _db.CreateCommand(sql);

        command.Parameters.AddWithValue("username", user.Username);
        command.Parameters.AddWithValue("email", user.Email);
        command.Parameters.AddWithValue("hashedPassword", user.HashedPassword);
        command.Parameters.AddWithValue("receiveEmails", user.ReceiveEmails);

        user.Id = (long)(await command.ExecuteScalarAsync())!;

        return user;
    }

    public async Task<User?> GetUserByUsername(string username)
    {
        const string sql= """
            SELECT id, username, email, hashed_password, receive_emails
            FROM "Users"
            WHERE username = @username;
            """;

        await using var command = _db.CreateCommand(sql);
        command.Parameters.AddWithValue("username", username);
        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new User
        {
            Id = reader.GetInt64(0),
            Username = reader.GetString(1),
            Email = reader.GetString(2),
            HashedPassword = reader.GetString(3),
            ReceiveEmails = reader.GetBoolean(4)
        };
    }

    public bool VerifyPassword(User user, string password)
    {
        var result = _passwordHasher.VerifyHashedPassword(user, user.HashedPassword, password);
        return result != PasswordVerificationResult.Failed;
    }
}