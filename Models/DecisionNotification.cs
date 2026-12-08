namespace WmBankingPortal.Models;

public class DecisionNotification
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public string CustomerId { get; set; } = "";
    public string Decision { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}