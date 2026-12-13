namespace CAPNEXAAPI.Models;

public class MilestoneRequirement
{
    public int Id { get; set; }
    public int MilestoneId { get; set; }
    public string Text { get; set; } = string.Empty;
    public int Order { get; set; }

    public Milestone Milestone { get; set; } = null!;
}
