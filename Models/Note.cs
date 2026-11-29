namespace WorldbuilderScriptorium.Models;

public class Note
{
    public long Id { get; set; }
    public string Content { get; set; } = "";
    public long UserId { get; set; }
    public long? ProjectId { get; set; }
    public string? ProjectName { get; set; }
}