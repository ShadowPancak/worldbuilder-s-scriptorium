namespace WorldbuilderScriptorium.Models;

public class ReassignGroupRequest
{
    public long GroupId { get; set; }
    public long NewParentId { get; set; }
}