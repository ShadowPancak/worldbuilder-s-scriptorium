namespace WorldbuilderScriptorium.Models;

public class CreateNoteRequest
{
    public string Content { get; set; } = "";
    public long? ProjectId { get; set; }
}