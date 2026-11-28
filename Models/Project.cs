namespace WorldbuilderScriptorium.Models;

public class Project
{
    public long Id { get; set; }
    public string ProjectName { get; set; } = "";
    public long UserId { get; set; }
    public string Description { get; set; } = "";
}