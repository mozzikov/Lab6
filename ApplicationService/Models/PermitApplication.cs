namespace ApplicationService.Models;

public class PermitApplication
{
    public int Id { get; set; }
    public string ApplicantName { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string BuildingType { get; set; } = string.Empty;
    public double AreaSqMeters { get; set; }
    public int Floors { get; set; }
    public string Status { get; set; } = "Submitted";
    public string? DecisionComment { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DecidedAt { get; set; }
}
