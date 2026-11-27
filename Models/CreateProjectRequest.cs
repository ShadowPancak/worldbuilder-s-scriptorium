namespace WorldbuilderScriptorium.Models;

public class CreateProjectRequest
{
    public long UserId { get; set; }
    public string ProjectName { get; set; } = "";
    public string Description { get; set; } = "";
}