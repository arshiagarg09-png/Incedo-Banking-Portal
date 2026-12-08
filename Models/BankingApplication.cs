namespace WmBankingPortal.Models;

public class BankingApplication
{
    public int Id { get; set; }
    public string CustomerId { get; set; } = "";
    public string Product { get; set; } = "";
    public string Status { get; set; } = "Submitted";
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
}