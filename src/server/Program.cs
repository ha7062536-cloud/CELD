
using Celd.Server.Api;
using Celd.Server.Data;
using Celd.Server.Data.History;
using Celd.Server.Data.Items;
using Celd.Server.Data.Reservations;
using Celd.Server.Infrastructure;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

// --------------------------------------------------
// PATH CONFIGURATION
// --------------------------------------------------

var serverDirectory = Directory.GetCurrentDirectory();

var possibleWebRoots = new[]
{
    Path.Combine(serverDirectory, "wwwroot"),
    Path.Combine(serverDirectory, "src", "server", "wwwroot"),
    Path.Combine(serverDirectory, "src", "client", "dist")
};

var webRoot = possibleWebRoots.FirstOrDefault(path =>
    File.Exists(Path.Combine(path, "index.html")));

if (webRoot is null)
{
    var searchedPaths = string.Join(
        Environment.NewLine,
        possibleWebRoots.Select(path => $" - {path}"));

    throw new InvalidOperationException(
        $"React frontend index.html was not found. Searched locations:{Environment.NewLine}{searchedPaths}");
}

Console.WriteLine($"Frontend directory: {webRoot}");
Console.WriteLine("Frontend index.html found successfully.");

// --------------------------------------------------
// APPLICATION CONFIGURATION
// --------------------------------------------------

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = serverDirectory,
    WebRootPath = webRoot
});

// --------------------------------------------------
// DATABASE CONFIGURATION
// --------------------------------------------------

var databaseDirectory = Path.Combine(serverDirectory, "src", "server");

Directory.CreateDirectory(databaseDirectory);

var connectionString =
    builder.Configuration.GetConnectionString("CeldDatabase")
    ?? $"Data Source={Path.Combine(databaseDirectory, "celd.db")}";

builder.Services.AddDbContext<CeldDbContext>(options =>
    options.UseSqlite(connectionString));

// --------------------------------------------------
// AUTHENTICATION CONFIGURATION
// --------------------------------------------------

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "celd-session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;

        options.Cookie.SecurePolicy =
            builder.Environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;

        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode =
                StatusCodes.Status401Unauthorized;

            return Task.CompletedTask;
        };

        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode =
                StatusCodes.Status403Forbidden;

            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization();

// --------------------------------------------------
// DEPENDENCY INJECTION
// --------------------------------------------------

builder.Services.AddScoped<ItemData>();
builder.Services.AddScoped<ReservationData>();
builder.Services.AddScoped<HistoryData>();

// --------------------------------------------------
// BUILD APPLICATION
// --------------------------------------------------

var app = builder.Build();

// --------------------------------------------------
// MIDDLEWARE CONFIGURATION
// --------------------------------------------------

app.UseMiddleware<ErrorHandling>();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

// --------------------------------------------------
// API ENDPOINTS
// --------------------------------------------------

app.MapGet("/api/health", () =>
    Results.Ok(new { status = "ok" }));

app.MapAuthEndpoints();
app.MapEquipmentEndpoints();
app.MapReservationEndpoints();
app.MapLendingEndpoints();

// --------------------------------------------------
// REACT FRONTEND FALLBACK
// --------------------------------------------------

app.MapFallbackToFile("index.html");

// --------------------------------------------------
// DATABASE INITIALIZATION
// --------------------------------------------------

using (var scope = app.Services.CreateScope())
{
    var database =
        scope.ServiceProvider.GetRequiredService<CeldDbContext>();

    await database.Database.EnsureCreatedAsync();

    await SeedData.InitializeAsync(database);
}

// --------------------------------------------------
// DEVELOPMENT BROWSER LAUNCH
// --------------------------------------------------

if (app.Environment.IsDevelopment())
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        var url = "http://127.0.0.1:5000";

        var chromePaths = new[]
        {
            Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFiles)
                + @"\Google\Chrome\Application\chrome.exe",

            Environment.GetFolderPath(
                Environment.SpecialFolder.ProgramFilesX86)
                + @"\Google\Chrome\Application\chrome.exe",

            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData)
                + @"\Google\Chrome\Application\chrome.exe"
        };

        var chrome = chromePaths.FirstOrDefault(File.Exists);

        try
        {
            if (chrome is not null)
            {
                System.Diagnostics.Process.Start(
                    new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = chrome,
                        Arguments = url,
                        UseShellExecute = true
                    });
            }
            else
            {
                System.Diagnostics.Process.Start(
                    new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = url,
                        UseShellExecute = true
                    });
            }
        }
        catch (Exception exception)
        {
            Console.WriteLine(
                $"Could not open browser automatically: {exception.Message}");
        }
    });
}

// --------------------------------------------------
// START APPLICATION
// --------------------------------------------------

app.Run();

public partial class Program;
