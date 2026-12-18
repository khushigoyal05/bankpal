using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using BankPal.Components;
using BankPal.Components.Account;
using BankPal.Data;
using BankPal.Seed;
using BankPal.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityUserAccessor>();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// On Azure App Service (Linux), /home is the only persisted directory.
// Override the connection string to use /home/data/app.db in production.
if (!builder.Environment.IsDevelopment())
{
    var dbDir = "/home/data";
    Directory.CreateDirectory(dbDir);
    connectionString = $"DataSource={dbDir}/app.db;Cache=Shared";
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false; // simplify for demo
        options.Password.RequireDigit = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequireUppercase = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

// Check the security stamp on every request so role changes and sign-outs apply immediately.
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);

builder.Services.ConfigureApplicationCookie(options =>
{
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

// App services
builder.Services.AddSingleton<LiveUpdates>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<IAiAssistant, LlmAiAssistant>();

// KYC files: Azure Blob Storage when a connection string is configured, otherwise a private local folder.
builder.Services.AddScoped<LocalFileStore>();
// On App Service, set it under Configuration > Connection strings as "BlobStorage" (type Custom).
if (!string.IsNullOrWhiteSpace(AzureBlobFileStore.GetConnectionString(builder.Configuration)))
    builder.Services.AddScoped<IFileStore, AzureBlobFileStore>();
else
    builder.Services.AddScoped<IFileStore>(sp => sp.GetRequiredService<LocalFileStore>());

// Rate limiting
builder.Services.AddMemoryCache();

// HttpClient for the AI provider
builder.Services.AddHttpClient();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

// Unknown URLs show the styled "Page not found" page instead of an empty 404 response.
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

// File download endpoint (checks auth and logs access)
app.MapGet("/api/files/download", async (
    string key,
    IFileStore fileStore,
    ApplicationDbContext db,
    Microsoft.AspNetCore.Http.HttpContext ctx) =>
{
    if (!ctx.User.Identity?.IsAuthenticated ?? true)
        return Results.Unauthorized();

    var userId = ctx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (string.IsNullOrEmpty(userId)) return Results.Unauthorized();

    // Find the KYC document and check ownership
    var doc = await db.KycDocuments
        .Include(d => d.CustomerProfile)
        .FirstOrDefaultAsync(d => d.StorageKey == key);

    if (doc == null) return Results.NotFound();

    if (!BankPal.Services.AccessRules.CanDownloadKyc(doc.CustomerProfile.UserId, userId, ctx.User.IsInRole("Admin")))
        return Results.Forbid();

    // Audit log
    db.AuditLogs.Add(new BankPal.Models.AuditLog
    {
        UserId = userId,
        Action = "KycAccessed",
        EntityType = "KycDocument",
        EntityId = doc.Id.ToString(),
        Details = $"Downloaded {doc.FileName}"
    });
    await db.SaveChangesAsync();

    var stream = await fileStore.GetAsync("kyc", key);
    if (stream == null) return Results.NotFound();

    return Results.Stream(stream, doc.ContentType, doc.FileName);
}).RequireAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAdditionalIdentityEndpoints();

// Seed data
await SeedData.InitializeAsync(app.Services);

app.Run();
