using Cardex.Application.DTOs;

namespace Cardex.Application.Interfaces.Integrations;

/// <summary>club registry: company and bank account codebooks.</summary>
public interface IClubRegistryClient
{
    Task<IReadOnlyList<CompanyDto>> GetCompaniesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<BankAccountDto>> GetAccountsAsync(string companyCode, bool cardAccountsOnly, CancellationToken ct = default);
}

/// <summary>HR directory: who the user is, who their supervisor is, who approves e-commerce.</summary>
public interface IUserDirectoryClient
{
    Task<HolderProfileDto?> GetProfileAsync(string userName, CancellationToken ct = default);
}

public sealed record MailAttachment(string FileName, byte[] Content);
public sealed record MailMessage(IReadOnlyList<string> To, IReadOnlyList<string> Cc, string Subject, string Body, IReadOnlyList<MailAttachment> Attachments);

public interface IMailSender
{
    Task SendAsync(MailMessage message, CancellationToken ct = default);
}
