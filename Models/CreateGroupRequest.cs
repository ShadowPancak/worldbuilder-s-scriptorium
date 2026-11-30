namespace WorldbuilderScriptorium.Models;

public class CreateGroupRequest
{
    public string GroupName { get; set; } = "";
    public long? ParentGroupId { get; set; }
}