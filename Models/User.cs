namespace WorldbuilderScriptorium.Models;

public class User
{
    public long Id { get; set; }
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string HashedPassword { get; set; } = "";
    public bool ReceiveEmails { get; set; }
}