namespace DecisionService.Models;

public class Decision
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public bool Approved { get; set; }
    public string Comment { get; set; } = string.Empty;
    public string RulesApplied { get; set; } = string.Empty;
    public double ConfidenceScore { get; set; }
    public DateTime CheckedAt { get; set; } = DateTime.UtcNow;
}

public class DecisionRule
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
