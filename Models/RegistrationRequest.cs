namespace WorldbuilderScriptorium.Models;

public class RegistrationRequest
{
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public bool ReceiveEmails { get; set; }
}