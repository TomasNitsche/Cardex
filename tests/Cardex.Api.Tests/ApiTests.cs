using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Cardex.Application.DTOs;

namespace Cardex.Api.Tests;

/// <summary>Who may call the API, how a user is recognised, and the sign-in endpoints — through the real HTTP pipeline.</summary>
public sealed partial class ApiTests
{
    [Fact]
    public async Task Without_the_shared_key_nothing_under_api_is_reachable()
    {
        await using var factory = new ApiFactory();

        using var none = factory.CreateWebClient(ApiFactory.Josef, key: null);
        using var wrong = factory.CreateWebClient(ApiFactory.Josef, key: "wrong-key");

        Assert.Equal(HttpStatusCode.Unauthorized, (await none.GetAsync("/api/lookups/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await wrong.GetAsync("/api/lookups/me")).StatusCode);
        // The sign-in endpoints are no exception: only the web app may ask for a code.
        Assert.Equal(HttpStatusCode.Unauthorized, (await none.PostAsJsonAsync("/api/auth/code", new SignInCodeRequest { Email = "a@cardex.test" })).StatusCode);
    }

    [Fact]
    public async Task With_the_key_the_user_header_decides_who_is_calling()
    {
        await using var factory = new ApiFactory();

        using var anonymous = factory.CreateWebClient();
        using var josef = factory.CreateWebClient(ApiFactory.Josef);

        Assert.Equal(HttpStatusCode.Forbidden, (await anonymous.GetAsync("/api/lookups/me")).StatusCode); // key, but no user
        var me = await josef.GetFromJsonAsync<CurrentUserDto>("/api/lookups/me");
        Assert.Equal(ApiFactory.Josef, me!.Id);
    }

    [Fact]
    public async Task A_deactivated_user_and_an_unknown_user_have_no_identity()
    {
        await using var factory = new ApiFactory();
        await factory.DeactivateAsync(ApiFactory.Josef);

        using var deactivated = factory.CreateWebClient(ApiFactory.Josef);
        using var unknown = factory.CreateWebClient(Guid.NewGuid());

        Assert.Equal(HttpStatusCode.Forbidden, (await deactivated.GetAsync("/api/lookups/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await unknown.GetAsync("/api/lookups/me")).StatusCode);
    }

    [Fact]
    public async Task Only_administrators_reach_the_allowed_domains()
    {
        await using var factory = new ApiFactory();

        using var requester = factory.CreateWebClient(ApiFactory.Josef);
        using var admin = factory.CreateWebClient(ApiFactory.Admin);

        Assert.Equal(HttpStatusCode.Forbidden, (await requester.GetAsync("/api/allowed-domains")).StatusCode);
        var domains = await admin.GetFromJsonAsync<List<AllowedDomainDto>>("/api/allowed-domains");
        Assert.Contains(domains!, d => d.Domain == "cardex.test");
    }

    [Fact]
    public async Task In_Development_without_a_configured_key_nothing_is_checked()
    {
        await using var factory = new ApiFactory(sharedKey: null);

        using var client = factory.CreateWebClient(ApiFactory.Josef, key: null);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/lookups/me")).StatusCode);
    }

    [Fact]
    public async Task A_person_signs_in_by_code_through_the_endpoints_and_is_then_known_to_the_API()
    {
        await using var factory = new ApiFactory();
        using var web = factory.CreateWebClient(); // the sign-in page has no user yet

        var asked = await web.PostAsJsonAsync("/api/auth/code", new SignInCodeRequest { Email = "new.person@cardex.test" });
        Assert.Equal(HttpStatusCode.OK, asked.StatusCode);
        Assert.False((await asked.Content.ReadFromJsonAsync<SignInCodeResponse>())!.Throttled);

        var mail = Assert.Single(factory.Mail.Outbox, m => m.To.Contains("new.person@cardex.test"));
        var code = CodePattern().Match(mail.Body).Groups[1].Value;
        var verified = await (await web.PostAsJsonAsync("/api/auth/verify", new SignInVerifyRequest { Email = "new.person@cardex.test", Code = code }))
            .Content.ReadFromJsonAsync<SignInVerifyResponse>();

        Assert.True(verified!.Success);
        using var asHim = factory.CreateWebClient(verified.UserId);
        var me = await asHim.GetFromJsonAsync<CurrentUserDto>("/api/lookups/me");
        Assert.Equal("New Person", me!.DisplayName);
        Assert.Equal("Requester", me.Role);
    }

    [Fact]
    public async Task A_refused_address_and_a_wrong_code_look_exactly_like_the_real_thing()
    {
        await using var factory = new ApiFactory();
        using var web = factory.CreateWebClient();

        var refused = await web.PostAsJsonAsync("/api/auth/code", new SignInCodeRequest { Email = "someone@not-allowed.example" });
        var wrong = await web.PostAsJsonAsync("/api/auth/verify", new SignInVerifyRequest { Email = "someone@not-allowed.example", Code = "123456" });

        Assert.Equal(HttpStatusCode.OK, refused.StatusCode);
        Assert.False((await refused.Content.ReadFromJsonAsync<SignInCodeResponse>())!.Throttled);
        Assert.DoesNotContain(factory.Mail.Outbox, m => m.To.Contains("someone@not-allowed.example"));
        Assert.False((await wrong.Content.ReadFromJsonAsync<SignInVerifyResponse>())!.Success);
    }

    [Fact]
    public async Task The_microsoft_endpoint_signs_nobody_in_unless_the_API_switched_it_on()
    {
        const string tenant = "11111111-2222-3333-4444-555555555555";
        var request = new SignInVerifiedRequest { Email = "member@cardex.test", ObjectId = Guid.NewGuid().ToString(), TenantId = tenant };

        await using (var off = new ApiFactory())
        {
            using var web = off.CreateWebClient();
            var result = await (await web.PostAsJsonAsync("/api/auth/microsoft", request)).Content.ReadFromJsonAsync<SignInVerifyResponse>();
            Assert.False(result!.Success);
        }

        await using var on = new ApiFactory(extra: new() { ["SignIn:MicrosoftEnabled"] = "true", ["SignIn:MicrosoftTenantId"] = tenant });
        using var client = on.CreateWebClient();
        var ok = await (await client.PostAsJsonAsync("/api/auth/microsoft", request)).Content.ReadFromJsonAsync<SignInVerifyResponse>();
        var wrongTenant = await (await client.PostAsJsonAsync("/api/auth/microsoft", new SignInVerifiedRequest { Email = "other@cardex.test", ObjectId = Guid.NewGuid().ToString(), TenantId = Guid.NewGuid().ToString() }))
            .Content.ReadFromJsonAsync<SignInVerifyResponse>();

        Assert.True(ok!.Success);
        Assert.False(wrongTenant!.Success);
    }

    // ── The application refuses to start with a weak setup ──

    [Fact]
    public void Outside_Development_a_missing_shared_key_stops_the_start()
    {
        using var factory = new ApiFactory(sharedKey: null, environment: "Production");

        var ex = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
        Assert.Contains("Api:SharedKey", ex.ToString());
    }

    [Fact]
    public void Outside_Development_a_missing_pepper_stops_the_start()
    {
        using var noPepper = new ApiFactory(environment: "Production", extra: new() { ["SignIn:CodePepper"] = "" });
        Assert.Contains("CodePepper", Assert.Throws<InvalidOperationException>(() => noPepper.CreateClient()).ToString());
    }

    [Fact]
    public void A_switched_on_microsoft_door_needs_a_tenant_guid_in_every_environment()
    {
        using var factory = new ApiFactory(extra: new() { ["SignIn:MicrosoftEnabled"] = "true", ["SignIn:MicrosoftTenantId"] = "organizations" });

        var ex = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
        Assert.Contains("MicrosoftTenantId", ex.ToString());
    }

    [GeneratedRegex(@"<strong>(\d{6})</strong>")]
    private static partial Regex CodePattern();
}
