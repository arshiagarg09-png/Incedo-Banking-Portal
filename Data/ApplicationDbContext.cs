using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WmBankingPortal.Models;

namespace WmBankingPortal.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
{
public DbSet<BankingApplication> BankingApplications => Set<BankingApplication>();
public DbSet<DecisionNotification> DecisionNotifications => Set<DecisionNotification>();
public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
public DbSet<TicketReply> TicketReplies => Set<TicketReply>();
public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
}
