namespace WorldbuilderScriptorium.Models;

public class Group
{
    public long Id { get; set; }
    public string GroupName { get; set; }
    public long? ParentGroupId { get; set; }
    public long? ProjectId { get; set; }
}