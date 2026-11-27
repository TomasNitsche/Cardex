using System.Globalization;
using System.Text.RegularExpressions;
using Cardex.Application.DTOs;
using Cardex.Domain.Entities;
using Cardex.Domain.Enums;

namespace Cardex.Application.Tests;

/// <summary>
/// Keeps <c>docs/</c> (business documentation and the sources of the in-app Help) in step with the application.
/// A failing test means the documentation is out of date — fix the documentation (see AI/Skills/documentation-upkeep.md),
/// or, for a genuinely new capability, extend the lists in this class.
/// </summary>
public sealed class DocumentationTests
{
    private static readonly string[] Audiences = ["requester", "assistant", "approver", "processor", "administrator"];

    /// <summary>Things that belong to another audience and must never appear in a help file.</summary>
    private static readonly Dictionary<string, string[]> ForbiddenTerms = new()
    {
        ["requester"] = ["To process", "mark completed", "Users & roles", "All cards & requests", "Administration", "Export", "To approve", "The card is for", "Someone else"],
        ["assistant"] = ["To process", "mark completed", "Users & roles", "All cards & requests", "Administration", "Export", "To approve"],
        ["approver"] = ["To process", "mark completed", "Users & roles", "All cards & requests", "Administration", "Export"],
        ["processor"] = ["Users & roles", "Administration"],
        ["administrator"] = []
    };

    // ── structure ───────────────────────────────────────────

    [Fact]
    public void Every_document_has_a_valid_header()
    {
        foreach (var file in AllDocs())
        {
            var header = Header(file);
            Assert.True(header.ContainsKey("title"), $"{Rel(file)}: missing 'title'");
            Assert.True(header.TryGetValue("audience", out var audience), $"{Rel(file)}: missing 'audience'");
            Assert.True(DateOnly.TryParseExact(header.GetValueOrDefault("reviewed"), "yyyy-MM-dd", out _), $"{Rel(file)}: 'reviewed' must be yyyy-MM-dd");

            var isHelp = Rel(file).StartsWith("docs/help/", StringComparison.Ordinal);
            if (isHelp)
            {
                Assert.Contains(audience, Audiences);
                Assert.Equal(Path.GetFileNameWithoutExtension(file), audience);   // help/requester.md has audience requester
                Assert.True(int.TryParse(header.GetValueOrDefault("order"), out _), $"{Rel(file)}: help files need a numeric 'order'");
            }
            else
            {
                Assert.Equal("business", audience);
            }
        }
    }

    [Fact]
    public void There_is_a_help_file_for_every_audience()
    {
        foreach (var audience in Audiences)
            Assert.True(File.Exists(Path.Combine(DocsDir(), "help", $"{audience}.md")), $"docs/help/{audience}.md is missing");
    }

    [Fact]
    public void Relative_links_point_to_existing_files()
    {
        foreach (var file in AllDocs())
        {
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"\]\(([^)#\s]+)(#[^)]*)?\)"))
            {
                var target = m.Groups[1].Value;
                if (target.StartsWith("http", StringComparison.OrdinalIgnoreCase)) continue;
                var full = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, target));
                Assert.True(File.Exists(full) || Directory.Exists(full), $"{Rel(file)}: broken link '{target}'");
            }
        }
    }

    // ── the documentation covers what the application has ──

    [Fact]
    public void Every_status_is_documented_and_known_to_the_requester()
    {
        var statuses = Read("business/statuses.md");
        var requesterHelp = Read("help/requester.md");

        foreach (var status in Enum.GetValues<RequestStatus>())
        {
            var label = RequestWorkflow.Label(status);
            Assert.True(statuses.Contains(label, StringComparison.Ordinal), $"statuses.md does not mention the status '{label}'");
            Assert.True(requesterHelp.Contains(label, StringComparison.Ordinal), $"help/requester.md does not explain the status '{label}'");
        }
        Assert.Contains("To process", statuses);   // the processor's name for Approved
    }

    [Fact]
    public void Every_request_type_is_documented()
    {
        var process = Read("business/process-change-and-block.md");
        foreach (var type in Enum.GetValues<RequestType>())
            Assert.True(process.Contains(RequestWorkflow.Label(type), StringComparison.Ordinal), $"process-change-and-block.md does not mention '{RequestWorkflow.Label(type)}'");
    }

    [Fact]
    public void Every_role_is_documented()
    {
        var roles = Read("business/roles.md");
        var admin = Read("business/administration.md");
        foreach (var role in Enum.GetValues<UserRole>())
        {
            Assert.Contains(RolePermissions.Label(role), roles);
            Assert.Contains(RolePermissions.Label(role), admin);
        }
    }

    [Fact]
    public void Every_phase_of_the_road_is_documented()
    {
        var statuses = Read("business/statuses.md");
        var card = new CardRequest { Status = RequestStatus.PendingSupervisor, ECommerce = true, HeadApproverEmail = "head@cardex.test" };
        var change = new CardRequest { Type = RequestType.Change, Status = RequestStatus.PendingSupervisor };

        var labels = RequestProgress.Build(card, []).Concat(RequestProgress.Build(change, [])).Select(s => s.Label).Distinct();

        foreach (var label in labels)
            Assert.True(statuses.Contains($"**{label}**", StringComparison.Ordinal), $"statuses.md does not describe the phase '{label}'");
    }

    [Fact]
    public void Every_lane_of_the_register_is_documented()
    {
        var statuses = Read("business/statuses.md");
        var processorHelp = Read("help/processor.md");

        foreach (var lane in Enum.GetValues<RequestLane>())
        {
            // Lane names as shown on the screen. A new lane has no mapping here on purpose: add it, and document it.
            var label = lane switch
            {
                RequestLane.ToProcess => "To process",
                RequestLane.InApproval => "In approval",
                RequestLane.Issued => "Issued",
                RequestLane.Blocked => "Blocked",
                RequestLane.Closed => "Closed",
                _ => throw new InvalidOperationException($"Lane {lane} is not documented — add it to the documentation and to this test.")
            };
            Assert.Contains($"**{label}**", statuses);
            Assert.Contains($"**{label}**", processorHelp);
        }
    }

    [Fact]
    public void Card_types_and_their_limits_match_the_documentation()
    {
        var process = Read("business/process-new-card.md");
        var requesterHelp = Read("help/requester.md");

        foreach (var type in CardTypeCatalog.All)
        {
            var maximum = type.MaxTotalLimit.ToString("N0", CultureInfo.InvariantCulture);
            Assert.True(process.Contains(type.Name) && process.Contains(maximum), $"process-new-card.md: card type {type.Name} / maximum {maximum}");
            Assert.True(requesterHelp.Contains(type.Name) && requesterHelp.Contains(maximum), $"help/requester.md: card type {type.Name} / maximum {maximum}");
            foreach (var value in new[] { type.DefaultCash, type.DefaultNonCash, type.DefaultTotal })
                Assert.Contains(value.ToString("N0", CultureInfo.InvariantCulture), process);
        }
    }

    [Fact]
    public void Business_rules_with_numbers_are_documented()
    {
        var process = Read("business/process-new-card.md");
        Assert.Contains($"**{Domain.Entities.CardRequest.MaxAssignedAccounts}**", process);   // max assigned accounts
        Assert.Contains("20 MB", process);                                                      // attachment size
        Assert.Contains("10 days", Read("business/process-change-and-block.md"));               // no new documents after a block
    }

    [Fact]
    public void The_synchronisation_point_is_recorded_in_a_readable_form()
    {
        // scripts/Check-DocumentationDrift.ps1 reads this line; a broken format would silently disable the catch-up.
        var text = File.ReadAllText(Path.Combine(DocsDir(), "documentation-sync.md"));
        Assert.Matches(@"Last synchronised commit:\s*`?([0-9a-fA-F]{7,40}|none)`?", text);
        Assert.True(File.Exists(Path.Combine(RepoRoot(), "scripts", "Check-DocumentationDrift.ps1")), "scripts/Check-DocumentationDrift.ps1 is missing");
    }

    // ── screenshot tasks and the interactive guide ─────────

    private static readonly string[] TaskStatuses = ["open", "delivered", "done"];

    [Fact]
    public void Screenshot_tasks_have_a_valid_header_and_a_conforming_name()
    {
        foreach (var file in TaskFiles())
        {
            Assert.Matches(@"^Task-create-new-screenshots-\d{8}-[a-z0-9-]+\.md$", Path.GetFileName(file));
            var header = Header(file);
            Assert.Contains(header.GetValueOrDefault("status") ?? "", TaskStatuses);
            Assert.True(DateOnly.TryParseExact(header.GetValueOrDefault("created"), "yyyy-MM-dd", out _), $"{Rel(file)}: 'created' must be yyyy-MM-dd");

            var inDoneFolder = Rel(file).Contains("/tasks/done/", StringComparison.Ordinal);
            Assert.Equal(inDoneFolder, header["status"] == "done");   // done tasks live in done/, nothing else does
        }
    }

    [Fact]
    public void Every_open_screenshot_task_is_listed_in_the_task_index()
    {
        var index = File.ReadAllText(Path.Combine(DocsDir(), "interactive-guide", "tasks", "README.md"));
        foreach (var file in TaskFiles().Where(f => Header(f)["status"] is "open" or "delivered"))
            Assert.True(index.Contains(Path.GetFileName(file), StringComparison.Ordinal),
                $"{Rel(file)} is open but not listed in docs/interactive-guide/tasks/README.md");
    }

    [Fact]
    public void The_guide_uses_existing_screenshots_and_stale_steps_have_an_open_task()
    {
        var guidePath = Path.Combine(DocsDir(), "interactive-guide", "guide.json");
        if (!File.Exists(guidePath)) return;   // the guide is not built yet — nothing to check

        var openTasks = string.Join("\n", TaskFiles().Where(f => Header(f)["status"] is "open" or "delivered").Select(File.ReadAllText));
        using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(guidePath));

        foreach (var role in json.RootElement.GetProperty("roles").EnumerateArray())
        foreach (var flow in role.GetProperty("flows").EnumerateArray())
        foreach (var step in flow.GetProperty("steps").EnumerateArray())
        {
            var id = step.GetProperty("id").GetString()!;
            var screenshot = step.GetProperty("screenshot").GetString()!;
            Assert.True(File.Exists(Path.Combine(DocsDir(), "interactive-guide", screenshot)), $"guide.json: step '{id}' points to a missing screenshot '{screenshot}'");

            var stale = step.TryGetProperty("stale", out var s) && s.ValueKind == System.Text.Json.JsonValueKind.True;
            if (stale)
                Assert.True(openTasks.Contains(id, StringComparison.Ordinal), $"guide.json: step '{id}' is stale but no open screenshot task names it");
        }
    }

    // ── separation of audiences ─────────────────────────────

    [Theory]
    [InlineData("requester")]
    [InlineData("assistant")]
    [InlineData("approver")]
    [InlineData("processor")]
    [InlineData("administrator")]
    public void A_help_file_mentions_nothing_that_belongs_to_another_audience(string audience)
    {
        var text = Read($"help/{audience}.md");
        foreach (var term in ForbiddenTerms[audience])
            Assert.False(text.Contains(term, StringComparison.OrdinalIgnoreCase),
                $"help/{audience}.md mentions '{term}', which belongs to another audience");
    }

    [Fact]
    public void Help_files_do_not_link_to_other_documents()
    {
        // Each help file must be readable on its own: its audience may not be allowed to open the others.
        foreach (var audience in Audiences.Where(a => a != "administrator"))
            Assert.DoesNotMatch(@"\]\((?!http)[^)]+\.md", Read($"help/{audience}.md"));
    }

    // ── helpers ─────────────────────────────────────────────

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Cardex.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Cardex.sln not found above the test output folder.");
    }

    private static string DocsDir() => Path.Combine(RepoRoot(), "docs");

    private static string[] AllDocs() => Directory.GetFiles(DocsDir(), "*.md", SearchOption.AllDirectories);

    /// <summary>The real task files (not the template or the folder READMEs), open and done.</summary>
    private static string[] TaskFiles() =>
        Directory.GetFiles(Path.Combine(DocsDir(), "interactive-guide", "tasks"), "Task-*.md", SearchOption.AllDirectories);

    private static string Rel(string file) => Path.GetRelativePath(RepoRoot(), file).Replace('\\', '/');

    private static string Read(string docsRelativePath) => File.ReadAllText(Path.Combine(DocsDir(), docsRelativePath));

    /// <summary>The "key: value" lines of the header between the opening and closing '---'. Trailing '# comments' are ignored.</summary>
    private static Dictionary<string, string> Header(string file)
    {
        var lines = File.ReadAllLines(file);
        Assert.True(lines.Length > 2 && lines[0].Trim() == "---", $"{Rel(file)}: must start with a '---' header");
        var end = Array.FindIndex(lines, 1, l => l.Trim() == "---");
        Assert.True(end > 0, $"{Rel(file)}: header is not closed with '---'");

        var result = new Dictionary<string, string>();
        foreach (var line in lines[1..end])
        {
            var colon = line.IndexOf(':');
            if (colon <= 0) continue;
            var value = line[(colon + 1)..];
            var hash = value.IndexOf(" #", StringComparison.Ordinal);
            if (hash >= 0) value = value[..hash];
            result[line[..colon].Trim()] = value.Trim();
        }
        return result;
    }
}
