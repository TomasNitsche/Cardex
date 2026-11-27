using Cardex.Application.Interfaces.Repositories;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;
using Cardex.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Cardex.Infrastructure.Tests;

/// <summary>
/// Runs the EF repositories against a real SQL Server. The test database (default <c>CardexTests</c>, created and migrated
/// by the tests themselves) is separate from the development database; override the connection with env var CARDEX_TEST_SQL.
/// Skipped when no server is reachable.
/// </summary>
public sealed class SqlPersistenceTests
{
    private const string DefaultConnection = "Server=localhost\\SQLEXPRESS;Database=CardexTests;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=3";

    private static Scope Build()
    {
        var connection = Environment.GetEnvironmentVariable("CARDEX_TEST_SQL") ?? DefaultConnection;
        try
        {
            // The database may not exist yet, so only check that the server answers.
            var server = new SqlConnectionStringBuilder(connection) { InitialCatalog = "master" };
            using var probe = new SqlConnection(server.ConnectionString);
            probe.Open();
        }
        catch (SqlException ex)
        {
            throw new Xunit.SkipException($"SQL Server not reachable: {ex.Message}");
        }

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Persistence:Provider"] = "Sql",
            ["ConnectionStrings:Cardex"] = connection,
            ["Database:AutoMigrate"] = "true"
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(config);
        var provider = services.BuildServiceProvider();
        provider.InitializeDatabaseAsync(config).GetAwaiter().GetResult(); // creates the test database and applies the migrations
        return new Scope(provider, connection);
    }

    [SkippableFact]
    public async Task Request_roundtrip_keeps_all_fields_and_accounts()
    {
        using var scope = Build();
        var sp = scope.Provider;
        var repo = sp.GetRequiredService<ICardRequestRepository>();
        await sp.GetRequiredService<IUserRepository>().AddIfNotExistsAsync(DevSeedData.Users()[0]);

        var r = NewRequest(DevSeedData.JosefId, $"sup-{Guid.NewGuid():N}@cardex.test");
        r.AssignedAccounts = [new() { AccountNumber = "A1/9900", Currency = "EUR" }, new() { AccountNumber = "A2/9900", Currency = "USD" }];
        await repo.SaveAsync(r);
        scope.Track(r.Id);

        Assert.NotEqual(Guid.Empty, r.Id);
        Assert.True(r.Number > 0);

        var loaded = await repo.GetByIdAsync(r.Id);
        Assert.NotNull(loaded);
        Assert.Equal(r.Number, loaded!.Number);
        Assert.Equal("Novák", loaded.LastName);
        Assert.Equal(RequestStatus.PendingSupervisor, loaded.Status);
        Assert.Equal(200_000m, loaded.WeeklyLimitTotal);
        Assert.Equal(["A1/9900", "A2/9900"], loaded.AssignedAccounts.Select(a => a.AccountNumber));
        Assert.Equal(DateTimeKind.Utc, loaded.CreatedAt.Kind);
    }

    [SkippableFact]
    public async Task Update_replaces_accounts_and_stores_processing_data()
    {
        using var scope = Build();
        var sp = scope.Provider;
        var repo = sp.GetRequiredService<ICardRequestRepository>();
        await sp.GetRequiredService<IUserRepository>().AddIfNotExistsAsync(DevSeedData.Users()[0]);

        var r = NewRequest(DevSeedData.JosefId, $"sup-{Guid.NewGuid():N}@cardex.test");
        r.AssignedAccounts = [new() { AccountNumber = "A1/9900", Currency = "EUR" }];
        await repo.SaveAsync(r);
        scope.Track(r.Id);

        r.AssignedAccounts = [new() { AccountNumber = "B1/9900", Currency = "USD" }];
        r.Status = RequestStatus.Completed;
        r.CardLast4 = "4821";
        r.CardValidTo = new DateOnly(2029, 10, 31);
        r.HandoverDate = new DateOnly(2026, 10, 7);
        r.SignedByHolder = true;
        r.ProcessorNote = "Handed over in person";
        await repo.SaveAsync(r);
        scope.Track(r.Id);

        var loaded = (await repo.GetByIdAsync(r.Id))!;
        Assert.Equal(RequestStatus.Completed, loaded.Status);
        Assert.Equal("4821", loaded.CardLast4);
        Assert.Equal(new DateOnly(2029, 10, 31), loaded.CardValidTo);
        Assert.Equal(new DateOnly(2026, 10, 7), loaded.HandoverDate);
        Assert.True(loaded.SignedByHolder);
        Assert.Equal("Handed over in person", loaded.ProcessorNote);
        Assert.Equal(["B1/9900"], loaded.AssignedAccounts.Select(a => a.AccountNumber));
    }

    [SkippableFact]
    public async Task Listing_filters_by_requester_and_by_pending_approver()
    {
        using var scope = Build();
        var sp = scope.Provider;
        var repo = sp.GetRequiredService<ICardRequestRepository>();
        var users = sp.GetRequiredService<IUserRepository>();
        foreach (var u in DevSeedData.Users()) await users.AddIfNotExistsAsync(u);

        var supervisor = $"sup-{Guid.NewGuid():N}@cardex.test";
        var mine = NewRequest(DevSeedData.JosefId, supervisor);
        var otherUsers = NewRequest(DevSeedData.MarieId, "someone.else@cardex.test");
        await repo.SaveAsync(mine);
        scope.Track(mine.Id);
        await repo.SaveAsync(otherUsers);
        scope.Track(otherUsers.Id);

        var byRequester = await repo.ListByRequesterAsync(DevSeedData.JosefId);
        Assert.Contains(byRequester, x => x.Id == mine.Id);
        Assert.DoesNotContain(byRequester, x => x.Id == otherUsers.Id);

        var pending = await repo.ListPendingForApproverAsync(supervisor.ToUpperInvariant());
        Assert.Single(pending);
        Assert.Equal(mine.Id, pending[0].Id);

        mine.Status = RequestStatus.Approved;
        await repo.SaveAsync(mine);
        scope.Track(mine.Id);
        Assert.Empty(await repo.ListPendingForApproverAsync(supervisor));
    }

    [SkippableFact]
    public async Task A_status_can_be_claimed_only_once()
    {
        using var scope = Build();
        var sp = scope.Provider;
        var repo = sp.GetRequiredService<ICardRequestRepository>();
        await sp.GetRequiredService<IUserRepository>().AddIfNotExistsAsync(DevSeedData.Users()[0]);
        var request = NewRequest(DevSeedData.JosefId, "sup@cardex.test");
        request.Status = RequestStatus.Approved;
        await repo.SaveAsync(request);
        scope.Track(request.Id);

        var claims = await Task.WhenAll(
            Enumerable.Range(0, 2).Select(_ => sp.CreateScope().ServiceProvider.GetRequiredService<ICardRequestRepository>()
                .TryChangeStatusAsync(request.Id, RequestStatus.Approved, RequestStatus.SentToBank, DateTime.UtcNow)));

        Assert.Single(claims, c => c);
        Assert.Equal(RequestStatus.SentToBank, (await repo.GetByIdAsync(request.Id))!.Status);
    }

    [SkippableFact]
    public async Task Change_request_and_block_state_roundtrip()
    {
        using var scope = Build();
        var sp = scope.Provider;
        var repo = sp.GetRequiredService<ICardRequestRepository>();
        await sp.GetRequiredService<IUserRepository>().AddIfNotExistsAsync(DevSeedData.Users()[0]);

        var card = NewRequest(DevSeedData.JosefId, "sup@cardex.test");
        card.Status = RequestStatus.Completed;
        await repo.SaveAsync(card);
        scope.Track(card.Id);

        var change = NewRequest(DevSeedData.JosefId, "sup@cardex.test");
        change.Type = RequestType.Change;
        change.TargetRequestId = card.Id;
        change.BlockCard = true;
        change.ResetBankingPassword = true;
        change.IssueNewAfterBlock = true;
        change.LimitChange = LimitChangeKind.Temporary;
        change.TemporaryFrom = new DateOnly(2026, 11, 1);
        change.TemporaryTo = new DateOnly(2026, 11, 30);
        await repo.SaveAsync(change);
        scope.Track(change.Id);

        var loaded = (await repo.GetByIdAsync(change.Id))!;
        Assert.Equal(RequestType.Change, loaded.Type);
        Assert.Equal(card.Id, loaded.TargetRequestId);
        Assert.True(loaded.BlockCard && loaded.ResetBankingPassword && loaded.IssueNewAfterBlock);
        Assert.Equal(LimitChangeKind.Temporary, loaded.LimitChange);
        Assert.Equal(new DateOnly(2026, 11, 30), loaded.TemporaryTo);

        card.IsBlocked = true;
        card.BlockedAt = new DateOnly(2026, 10, 7);
        await repo.SaveAsync(card);
        var blocked = (await repo.GetByIdAsync(card.Id))!;
        Assert.True(blocked.IsBlocked);
        Assert.Equal(new DateOnly(2026, 10, 7), blocked.BlockedAt);
        Assert.Null(blocked.TargetRequestId);
        Assert.Null(blocked.LimitChange);
    }

    [SkippableFact]
    public async Task User_create_update_and_duplicate_rules()
    {
        using var scope = Build();
        var users = scope.Provider.GetRequiredService<IUserRepository>();
        var tag = Guid.NewGuid().ToString("N")[..8];
        var user = new AppUser { Id = Guid.NewGuid(), UserName = $"it.{tag}", DisplayName = "Integration Test", Email = $"it.{tag}@cardex.test", Role = UserRole.Requester, IsActive = true };
        await users.AddAsync(user);
        scope.TrackUser(user.Id);

        user.Role = UserRole.Processor;
        user.DisplayName = "Integration Test 2";
        user.IsActive = false;
        await users.UpdateAsync(user);

        var loaded = (await users.GetByUserNameAsync(user.UserName))!;
        Assert.Equal(UserRole.Processor, loaded.Role);
        Assert.Equal("Integration Test 2", loaded.DisplayName);
        Assert.False(loaded.IsActive);

        // The database refuses a duplicate user name even if the application check was bypassed.
        var dup = new AppUser { Id = Guid.NewGuid(), UserName = user.UserName, DisplayName = "x", Email = $"other.{tag}@cardex.test", Role = UserRole.Requester };
        // EF wraps the database error; the cause is the unique index.
        var ex = await Assert.ThrowsAsync<Microsoft.EntityFrameworkCore.DbUpdateException>(() => users.AddAsync(dup));
        Assert.IsType<SqlException>(ex.InnerException);
    }

    [SkippableFact]
    public async Task Approver_functions_query_finds_requests_naming_the_person()
    {
        using var scope = Build();
        var repo = scope.Provider.GetRequiredService<ICardRequestRepository>();
        await scope.Provider.GetRequiredService<IUserRepository>().AddIfNotExistsAsync(DevSeedData.Users()[0]);

        var supervisor = $"sup-{Guid.NewGuid():N}@cardex.test";
        var head = $"head-{Guid.NewGuid():N}@cardex.test";
        var r = NewRequest(DevSeedData.JosefId, supervisor);
        r.ECommerce = true;
        r.HeadApproverEmail = head;
        r.Status = RequestStatus.Completed;   // any status counts
        await repo.SaveAsync(r);
        scope.Track(r.Id);

        Assert.Single(await repo.ListNamedAsApproverAsync(supervisor));
        Assert.Single(await repo.ListNamedAsApproverAsync(head.ToUpperInvariant()));
        Assert.Empty(await repo.ListNamedAsApproverAsync("nobody@cardex.test"));
    }

    [SkippableFact]
    public async Task Documents_and_audit_roundtrip()
    {
        using var scope = Build();
        var sp = scope.Provider;
        var repo = sp.GetRequiredService<ICardRequestRepository>();
        var documents = sp.GetRequiredService<IDocumentRepository>();
        var audit = sp.GetRequiredService<IAuditRepository>();
        await sp.GetRequiredService<IUserRepository>().AddIfNotExistsAsync(DevSeedData.Users()[0]);

        var r = NewRequest(DevSeedData.JosefId, "sup@cardex.test");
        await repo.SaveAsync(r);
        scope.Track(r.Id);

        var doc = new RequestDocument
        {
            Id = Guid.NewGuid(), RequestId = r.Id, FileName = "id-front.pdf", ContentType = "application/pdf", SizeBytes = 1234,
            StorageKey = "k/id-front.pdf", UploadedByUserId = DevSeedData.JosefId, UploadedByName = "Josef Novák", UploadedAt = DateTime.UtcNow
        };
        await documents.AddAsync(doc);
        Assert.Equal("id-front.pdf", (await documents.GetByIdAsync(doc.Id))!.FileName);
        Assert.Single(await documents.ListByRequestAsync(r.Id));
        await documents.DeleteAsync(doc.Id);
        Assert.Null(await documents.GetByIdAsync(doc.Id));

        await audit.AddAsync(new AuditEntry { Id = Guid.NewGuid(), RequestId = r.Id, At = DateTime.UtcNow, UserId = DevSeedData.JosefId, UserName = "Josef Novák", Action = "Submitted", Detail = "x" });
        var history = await audit.ListByRequestAsync(r.Id);
        Assert.Equal("Submitted", Assert.Single(history).Action);
    }

    private static CardRequest NewRequest(Guid requester, string supervisorEmail) => new()
    {
        Type = RequestType.New,
        Status = RequestStatus.PendingSupervisor,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow,
        RequesterUserId = requester,
        CompanyCode = "SPA", CompanyName = "HC Sparta Praha",
        MainAccount = new() { AccountNumber = "1000101001/9900", Currency = "CZK" },
        FirstName = "Josef", LastName = "Novák", Email = "josef.novak@cardex.test", Mobile = "+420 601 000 001", JobPosition = "Accountant",
        SupervisorName = "Pavel Miler", SupervisorEmail = supervisorEmail, SupervisorPhone = "+420 601 000 002",
        CardTypeCode = "MC_EMBOSSED", WeeklyLimitCash = 20_000, WeeklyLimitNonCash = 180_000, WeeklyLimitTotal = 200_000
    };


    [SkippableFact]
    public async Task A_microsoft_object_id_belongs_to_one_account_and_is_found_in_any_case()
    {
        using var scope = Build();
        var users = scope.Provider.GetRequiredService<IUserRepository>();
        var oid = Guid.NewGuid().ToString();
        var tag = Guid.NewGuid().ToString("N");
        var first = new AppUser { Id = Guid.NewGuid(), UserName = $"ms1.{tag}", DisplayName = "One", Email = $"ms1.{tag}@cardex.test", Role = UserRole.Requester };
        var second = new AppUser { Id = Guid.NewGuid(), UserName = $"ms2.{tag}", DisplayName = "Two", Email = $"ms2.{tag}@cardex.test", Role = UserRole.Requester };
        scope.TrackUser(first.Id);
        scope.TrackUser(second.Id);
        await users.AddAsync(first);
        await users.AddAsync(second);

        Assert.True(await users.LinkMicrosoftObjectIdAsync(first.Id, oid.ToUpperInvariant()));

        Assert.Equal(first.Id, (await users.GetByMicrosoftObjectIdAsync(oid))!.Id);
        Assert.Null(await users.GetByMicrosoftObjectIdAsync(Guid.NewGuid().ToString()));
        // A bound account is never re-bound (the UPDATE is conditional), and one identity never binds a second account (unique index).
        Assert.False(await users.LinkMicrosoftObjectIdAsync(first.Id, Guid.NewGuid().ToString()));
        Assert.Equal(first.Id, (await users.GetByMicrosoftObjectIdAsync(oid))!.Id);
        var clash = await Record.ExceptionAsync(() => users.LinkMicrosoftObjectIdAsync(second.Id, oid));
        Assert.True(clash is SqlException || clash?.InnerException is SqlException, $"Expected a SqlException, got {clash?.GetType().Name ?? "none"}.");
    }

    [SkippableFact]
    public async Task A_database_made_by_the_former_sql_scripts_gets_a_clear_message_instead_of_a_raw_error()
    {
        using var _ = Build(); // skips when no SQL Server answers
        var template = Environment.GetEnvironmentVariable("CARDEX_TEST_SQL") ?? DefaultConnection;
        var name = "CardexLegacy" + Guid.NewGuid().ToString("N")[..8];
        var master = new SqlConnectionStringBuilder(template) { InitialCatalog = "master" }.ConnectionString;
        var legacy = new SqlConnectionStringBuilder(template) { InitialCatalog = name }.ConnectionString;

        static async Task Run(string connection, string sql)
        {
            await using var conn = new SqlConnection(connection);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
        }

        await Run(master, $"CREATE DATABASE [{name}]");
        try
        {
            await Run(legacy, "CREATE TABLE dbo.Users (Id int)"); // the tables exist, the migration history does not

            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Persistence:Provider"] = "Sql", ["ConnectionStrings:Cardex"] = legacy, ["Database:AutoMigrate"] = "true"
            }).Build();
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddInfrastructure(config);
            await using var provider = services.BuildServiceProvider();

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => provider.InitializeDatabaseAsync(config));
            Assert.Contains("former SQL scripts", ex.Message);
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await Run(master, $"ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]");
        }
    }
    [SkippableFact]
    public async Task Allowed_domains_are_unique_and_found_by_their_lower_case_name()
    {
        using var scope = Build();
        var domains = scope.Provider.GetRequiredService<IAllowedDomainRepository>();
        var name = $"d{Guid.NewGuid():N}.example";
        scope.TrackDomain(name);

        await domains.AddAsync(new AllowedDomain { Id = Guid.NewGuid(), Domain = name, CompanyName = "Test company", IsActive = true });

        var found = await domains.GetByDomainAsync(name.ToUpperInvariant());
        Assert.NotNull(found);
        Assert.Equal("Test company", found!.CompanyName);

        found.IsActive = false;
        await domains.UpdateAsync(found);
        Assert.False((await domains.GetByDomainAsync(name))!.IsActive);

        var duplicate = await Assert.ThrowsAsync<Microsoft.EntityFrameworkCore.DbUpdateException>(
            () => domains.AddAsync(new AllowedDomain { Id = Guid.NewGuid(), Domain = name, CompanyName = "Again", IsActive = true }));
        Assert.IsType<SqlException>(duplicate.InnerException);
    }

    [SkippableFact]
    public async Task Sign_in_codes_are_counted_replaced_and_purged()
    {
        using var scope = Build();
        var codes = scope.Provider.GetRequiredService<ISignInCodeRepository>();
        var email = $"u{Guid.NewGuid():N}@example.test";
        scope.TrackCodeEmail(email);
        var now = new DateTime(2026, 11, 26, 9, 0, 0, DateTimeKind.Utc);

        var first = new SignInCode { Id = Guid.NewGuid(), Email = email, CodeHash = "AB", CreatedAt = now, ExpiresAt = now.AddMinutes(10), RequestIp = "10.1.2.3" };
        await codes.AddAsync(first);
        Assert.Equal(first.Id, (await codes.GetLatestUsableAsync(email, now.AddMinutes(1)))!.Id);
        Assert.Null(await codes.GetLatestUsableAsync(email, now.AddMinutes(11)));
        Assert.Equal(1, await codes.CountByEmailSinceAsync(email, now.AddMinutes(-15)));
        Assert.Equal(DateTimeKind.Utc, (await codes.GetLatestUsableAsync(email, now.AddMinutes(1)))!.CreatedAt.Kind);

        Assert.True(await codes.TryRegisterAttemptAsync(first.Id, 5));
        Assert.True(await codes.TryRegisterAttemptAsync(first.Id, 5));
        Assert.Equal(2, (await codes.GetLatestUsableAsync(email, now.AddMinutes(1)))!.Attempts);

        await codes.InvalidateUsableAsync(email, now.AddMinutes(1));
        Assert.Null(await codes.GetLatestUsableAsync(email, now.AddMinutes(1)));

        await codes.DeleteCreatedBeforeAsync(now.AddDays(1));
        Assert.Equal(0, await codes.CountByEmailSinceAsync(email, now.AddDays(-1)));
    }

    [SkippableFact]
    public async Task Parallel_attempts_cannot_beat_the_limit_and_a_code_is_consumed_only_once()
    {
        using var scope = Build();
        var email = $"u{Guid.NewGuid():N}@example.test";
        scope.TrackCodeEmail(email);
        var now = new DateTime(2026, 11, 26, 9, 0, 0, DateTimeKind.Utc);
        var id = Guid.NewGuid();
        await using (var setup = scope.Provider.CreateAsyncScope())
            await setup.ServiceProvider.GetRequiredService<ISignInCodeRepository>()
                .AddAsync(new SignInCode { Id = id, Email = email, CodeHash = "AB", CreatedAt = now, ExpiresAt = now.AddMinutes(10) });

        // Every caller has its own scope (own connection), like parallel web requests.
        async Task<bool> Attempt()
        {
            await using var s = scope.Provider.CreateAsyncScope();
            return await s.ServiceProvider.GetRequiredService<ISignInCodeRepository>().TryRegisterAttemptAsync(id, 5);
        }
        async Task<bool> Consume()
        {
            await using var s = scope.Provider.CreateAsyncScope();
            return await s.ServiceProvider.GetRequiredService<ISignInCodeRepository>().TryConsumeAsync(id, now);
        }

        var attempts = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(Attempt)));
        Assert.Equal(5, attempts.Count(a => a));

        var consumed = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(Consume)));
        Assert.Equal(1, consumed.Count(c => c));
    }
}

/// <summary>Owns the service provider and removes the requests a test created, so the dev database stays clean.</summary>
internal sealed class Scope(ServiceProvider provider, string connection) : IDisposable
{
    private readonly List<Guid> _ids = [];
    private readonly List<Guid> _userIds = [];

    public ServiceProvider Provider { get; } = provider;

    public void Track(Guid requestId) => _ids.Add(requestId);

    public void TrackUser(Guid userId) => _userIds.Add(userId);

    private readonly List<string> _domains = [];
    private readonly List<string> _codeEmails = [];

    public void TrackDomain(string domain) => _domains.Add(domain);

    public void TrackCodeEmail(string email) => _codeEmails.Add(email);

    public void Dispose()
    {
        if (_ids.Count > 0)
        {
            using var conn = new SqlConnection(connection);
            conn.Open();
            foreach (var id in Enumerable.Reverse(_ids))   // newest first: changes reference their card
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM dbo.AuditEntries WHERE RequestId=@id; DELETE FROM dbo.RequestDocuments WHERE RequestId=@id; DELETE FROM dbo.CardRequests WHERE Id=@id;";
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }
        if (_userIds.Count > 0)
        {
            using var conn = new SqlConnection(connection);
            conn.Open();
            foreach (var id in _userIds)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM dbo.AuditEntries WHERE UserId=@id; DELETE FROM dbo.Users WHERE Id=@id;";
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }
        }
        if (_domains.Count > 0 || _codeEmails.Count > 0)
        {
            using var conn = new SqlConnection(connection);
            conn.Open();
            foreach (var domain in _domains)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM dbo.AllowedDomains WHERE Domain=@d";
                cmd.Parameters.AddWithValue("@d", domain);
                cmd.ExecuteNonQuery();
            }
            foreach (var email in _codeEmails)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM dbo.SignInCodes WHERE Email=@e";
                cmd.Parameters.AddWithValue("@e", email);
                cmd.ExecuteNonQuery();
            }
        }
        Provider.Dispose();
    }
}
