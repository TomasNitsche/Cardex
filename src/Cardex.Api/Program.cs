using Cardex.Api.Middleware;
using Cardex.Api.Security;
using Cardex.Application;
using Cardex.Application.Interfaces.Security;
using Cardex.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentUserAccessor>();
builder.Services.AddScoped<ICurrentUserAccessor>(sp => sp.GetRequiredService<CurrentUserAccessor>());

builder.Services.AddControllers();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Info.Title = "Cardex API";
        document.Info.Version = "v1";
        document.Info.Description = "Corporate card issuance register";
        return Task.CompletedTask;
    });
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() is { Length: > 0 } configured
    ? configured
    : ["https://localhost:7399", "http://localhost:5399"];
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

// The Microsoft door must name its tenant: without a GUID it would not know whose identities to accept.
if (app.Configuration.GetValue("SignIn:MicrosoftEnabled", false) && !Guid.TryParse(app.Configuration["SignIn:MicrosoftTenantId"], out _))
    throw new InvalidOperationException("SignIn:MicrosoftEnabled needs SignIn:MicrosoftTenantId, the tenant id (a GUID) of the company.");

// Outside Development the API trusts only the web app (shared key), and codes cannot be hashed without a pepper — a missing setting must stop the start, not weaken the security.
// (Not while the OpenAPI contract is generated at build time: that run starts the app in the default environment.)
if (!app.Environment.IsDevelopment() && System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name != "GetDocument.Insider")
{
    if (string.IsNullOrWhiteSpace(app.Configuration["Api:SharedKey"]))
        throw new InvalidOperationException("Api:SharedKey is required outside Development (the web app sends it as X-Cardex-Api-Key).");
    if (string.IsNullOrWhiteSpace(app.Configuration["SignIn:CodePepper"]))
        throw new InvalidOperationException("SignIn:CodePepper is required outside Development.");
}

// Creates the in-memory store or, with Database:AutoMigrate=true, applies pending EF migrations. A failure here stops the start on purpose.
await app.Services.InitializeDatabaseAsync(app.Configuration);

if (builder.Configuration.GetValue("DevSeedOnStartup", false))
{
    try
    {
        using var scope = app.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<Cardex.Application.Interfaces.Services.IDevSeedService>();
        app.Logger.LogInformation("{Message}", await seeder.SeedAsync());
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Dev seed skipped. With Persistence:Provider=Sql the database must be migrated first (Database:AutoMigrate=true or dotnet ef database update).");
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseMiddleware<ApiKeyMiddleware>();
app.UseMiddleware<UnauthorizedExceptionMiddleware>();
app.UseMiddleware<WebUserContextMiddleware>();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program;
