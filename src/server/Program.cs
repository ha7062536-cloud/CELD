using Celd.Server.Api;
using Celd.Server.Data;
using Celd.Server.Data.History;
using Celd.Server.Data.Items;
using Celd.Server.Data.Reservations;
using Celd.Server.Infrastructure;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var serverDirectory = Directory.GetCurrentDirectory();
var webRoot = Path.Combine(serverDirectory, "src", "server", "wwwroot");
if (!Directory.Exists(webRoot))
{
	webRoot = Path.Combine(serverDirectory, "src", "client", "dist");
}
Directory.CreateDirectory(webRoot);
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
	Args = args,
	ContentRootPath = serverDirectory,
	WebRootPath = webRoot
});

var databaseDirectory = Path.Combine(serverDirectory, "src", "server");
Directory.CreateDirectory(databaseDirectory);
builder.Services.AddDbContext<CeldDbContext>(options =>
	options.UseSqlite(builder.Configuration.GetConnectionString("CeldDatabase")
		?? $"Data Source={Path.Combine(databaseDirectory, "celd.db")}"));
builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
		.AddCookie(options =>
		{
			options.Cookie.Name = "celd-session";
			options.Cookie.HttpOnly = true;
			options.Cookie.SameSite = SameSiteMode.Lax;
			options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
					? CookieSecurePolicy.SameAsRequest
					: CookieSecurePolicy.Always;
			options.Events.OnRedirectToLogin = context =>
			{
				context.Response.StatusCode = StatusCodes.Status401Unauthorized;
				return Task.CompletedTask;
			};
			options.Events.OnRedirectToAccessDenied = context =>
			{
				context.Response.StatusCode = StatusCodes.Status403Forbidden;
				return Task.CompletedTask;
			};
		});
builder.Services.AddAuthorization();
builder.Services.AddScoped<ItemData>();
builder.Services.AddScoped<ReservationData>();
builder.Services.AddScoped<HistoryData>();

var app = builder.Build();

app.UseMiddleware<ErrorHandling>();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapFallbackToFile("index.html");
app.UseAuthentication();
app.Use(async (context, next) =>
{
	var isWrite = HttpMethods.IsPost(context.Request.Method)
			|| HttpMethods.IsPut(context.Request.Method)
			|| HttpMethods.IsPatch(context.Request.Method)
			|| HttpMethods.IsDelete(context.Request.Method);

	if (isWrite && context.Request.Path.StartsWithSegments("/api"))
	{
		var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
		try
		{
			await antiforgery.ValidateRequestAsync(context);
		}
		catch (AntiforgeryValidationException)
		{
			context.Response.StatusCode = StatusCodes.Status400BadRequest;
			await context.Response.WriteAsJsonAsync(new { error = "A valid CSRF token is required." });
			return;
		}
	}

	await next();
});
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));
app.MapAuthEndpoints();
app.MapEquipmentEndpoints();
app.MapReservationEndpoints();
app.MapLendingEndpoints();

using (var scope = app.Services.CreateScope())
{
	var database = scope.ServiceProvider.GetRequiredService<CeldDbContext>();
	await database.Database.EnsureCreatedAsync();
	await SeedData.InitializeAsync(database);
}

if (app.Environment.IsDevelopment())
{
	app.Lifetime.ApplicationStarted.Register(() =>
	{
		var url = "http://127.0.0.1:5000";
		var chromePaths = new[]
		{
			Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + @"\Google\Chrome\Application\chrome.exe",
			Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) + @"\Google\Chrome\Application\chrome.exe",
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\Google\Chrome\Application\chrome.exe"
		};
		var chrome = chromePaths.FirstOrDefault(File.Exists);
		try
		{
			if (chrome is not null)
			{
				System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
				{
					FileName = chrome,
					Arguments = url,
					UseShellExecute = true
				});
			}
			else
			{
				System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
				{
					FileName = url,
					UseShellExecute = true
				});
			}
		}
		catch
		{
		}
	});
}

app.Run();

public partial class Program;