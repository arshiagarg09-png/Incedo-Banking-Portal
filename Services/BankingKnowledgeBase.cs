using System.Text.RegularExpressions;

namespace WmBankingPortal.Services;

public record HelpArticle(string Id, string Title, string Text, string[] Keywords);

public static class BankingKnowledgeBase
{
    private static readonly HelpArticle[] Articles =
    [
        new("KB-01", "Uploading KYC",
            "Open your application and upload a fake PNG up to 5 MB. " +
            "Keep identity documents out of support messages.",
            ["kyc", "upload", "document", "png"]),

        new("KB-02", "Checking application decisions",
            "Open Your Applications to see the status. Approval and rejection " +
            "messages appear above the list after an admin makes a decision.",
            ["application", "status", "decision", "approved", "rejected"]),

        new("KB-03", "Savings and credit card applications",
            "On the Applications page, choose Savings account or Credit card " +
            "and select Continue. Each submission gets a reference number.",
            ["savings", "credit", "card", "apply"]),

        new("KB-04", "Following up on a support ticket",
            "Open Customer support to see your ticket status, estimated " +
            "response time, and any replies.",
            ["support", "ticket", "reply", "eta"])
    ];

    public static IReadOnlyList<HelpArticle> FindRelevant(string ticketText)
    {
        var words = Regex.Matches(ticketText.ToLowerInvariant(), "[a-z]+")
            .Select(match => match.Value)
            .ToHashSet();

        return Articles
            .Select(article => new
            {
                Article = article,
                Score = article.Keywords.Count(words.Contains)
            })
            .Where(result => result.Score > 0)
            .OrderByDescending(result => result.Score)
            .ThenBy(result => result.Article.Id)
            .Take(2)
            .Select(result => result.Article)
            .ToList();
    }
}