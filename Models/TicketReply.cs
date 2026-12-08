namespace WmBankingPortal.Models;

public class TicketReply
{
    public int Id { get; set; }
    public int SupportTicketId { get; set; }
    public SupportTicket SupportTicket { get; set; } = null!;
    public string Message { get; set; } = "";
    public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;
}