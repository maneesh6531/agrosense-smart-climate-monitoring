using ClimateMonitoringSystem.Data;
using ClimateMonitoringSystem.Filters;
using ClimateMonitoringSystem.Models;
using ClimateMonitoringSystem.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

// Load environment variables from local .env file if present (for local development)
LoadDotEnvFile();

// Check if running in automated verification test mode
if (args.Contains("--test"))
{
    var exitCode = await AppTestRunner.RunAllTestsAsync();
    Environment.Exit(exitCode);
    return;
}

var builder = WebApplication.CreateBuilder(args);

// Configure port for Render or local hosting
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

// Add MVC services with graceful handling for expired/invalid antiforgery tokens
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<HandleInvalidAntiforgeryFilter>();
});

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "AgroSense.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

// Configure Supabase PostgreSQL with Entity Framework Core
var supabaseConnectionString = DatabaseConnectionHelper.GetSupabaseConnectionString(builder.Configuration);
if (string.IsNullOrWhiteSpace(supabaseConnectionString) && !EF.IsDesignTime)
{
    throw new InvalidOperationException(
        "SUPABASE_DB_CONNECTION is not configured. Add it to your .env file for local development or to your environment variables in production.");
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(supabaseConnectionString ?? "Host=localhost;Database=agrosense_design"));

// Persist Data Protection keys across container restarts and deployments
var dataProtectionKeysPath = Environment.GetEnvironmentVariable("DATA_PROTECTION_KEYS_PATH");
var dataProtectionBuilder = builder.Services.AddDataProtection()
    .SetApplicationName("AgroSense");

if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    Directory.CreateDirectory(dataProtectionKeysPath);
    dataProtectionBuilder.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
}
else
{
    dataProtectionBuilder.PersistKeysToDbContext<ApplicationDbContext>();
}

// Configure ASP.NET Core Identity with secure password & unique email policies
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders()
.AddClaimsPrincipalFactory<ApplicationUserClaimsPrincipalFactory>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/Login";
    options.Cookie.Name = "AgroSense.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(12);
    options.SlidingExpiration = true;
});

// Register in-memory cache for weather & geocoding data
builder.Services.AddMemoryCache();

// Register distributed cache and session for location persistence
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(4);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Register User Location Service for centralized synchronization
builder.Services.AddScoped<IUserLocationService, UserLocationService>();

// Register typed HttpClient for WeatherService with custom headers and timeout
builder.Services.AddHttpClient<WeatherService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
    client.DefaultRequestHeaders.Add("User-Agent", "AgroSense-ClimateMonitoring/1.0");
});

var app = builder.Build();

// Forwarded headers for reverse proxies (Render, Cloudflare, etc.)
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Climate/Dashboard");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Enable session state
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Climate}/{action=Dashboard}/{id?}");

app.Run();

static void LoadDotEnvFile()
{
    var candidatePaths = new[]
    {
        Path.Combine(Directory.GetCurrentDirectory(), ".env"),
        Path.Combine(AppContext.BaseDirectory, ".env")
    };

    foreach (var filePath in candidatePaths)
    {
        if (File.Exists(filePath))
        {
            try
            {
                foreach (var line in File.ReadAllLines(filePath))
                {
                    var trimmed = line.Trim();
                    if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith('#')) continue;
                    var eqIdx = trimmed.IndexOf('=');
                    if (eqIdx > 0)
                    {
                        var key = trimmed.Substring(0, eqIdx).Trim();
                        var val = trimmed.Substring(eqIdx + 1).Trim().Trim('"', '\'');
                        if (!string.IsNullOrEmpty(key) && string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
                        {
                            Environment.SetEnvironmentVariable(key, val);
                        }
                    }
                }
            }
            catch { }
            break;
        }
    }
}
