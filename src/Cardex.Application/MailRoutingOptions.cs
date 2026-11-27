namespace Cardex.Application;

/// <summary>Fixed mail addresses used by the workflow (config section <c>MailRouting</c>).</summary>
public sealed class MailRoutingOptions
{
    public const string SectionName = "MailRouting";

    /// <summary>Arena Bank — receives approved requests with attachments.</summary>
    public string BankAddress { get; set; } = "bank@example.test";

    /// <summary>Card Office — copied on bank mails.</summary>
    public string ProcessorAddress { get; set; } = "card-office@example.test";

    /// <summary>Public address of the web app (e.g. https://cardex.company.example); approval mails link to a request under it. Empty = no link.</summary>
    public string AppBaseUrl { get; set; } = "";
}
