namespace WmBankingPortal.Models;

public class SupportTicket
{
    public int Id { get; set; }
    public string CustomerId { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Message { get; set; } = "";
    public string Status { get; set; } = "Open";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime EstimatedResponseAtUtc { get; set; } = DateTime.UtcNow.AddDays(1);
}