using CampusLibrary.Data;
using CampusLibrary.Helpers;
using CampusLibrary.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---- database: one SQLite file, created and filled with demo data on the first start ----------------------
// Where the data lives (database file + encryption keys of the cookies):
//  1. the DATA_DIR setting if present (absolute path, or relative to the application folder);
//  2. otherwise the "private" folder that shared hosts such as MonsterASP.NET put next to "wwwroot" (it survives redeployments);
//  3. otherwise ./App_Data (local development).
var contentRoot = builder.Environment.ContentRootPath;
var hostPrivateDir = Path.GetFullPath(Path.Combine(contentRoot, "..", "private"));
var configuredDir = builder.Configuration["DATA_DIR"];
var dataDir = !string.IsNullOrWhiteSpace(configuredDir) ? Path.GetFullPath(Path.Combine(contentRoot, configuredDir))
    : Directory.Exists(hostPrivateDir) ? Path.Combine(hostPrivateDir, "campus-library")
    : Path.Combine(contentRoot, "App_Data");
Directory.CreateDirectory(dataDir);
var connectionString = $"Data Source={Path.Combine(dataDir, "campus-library.db")}";
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

// ---- encryption keys of the login cookie and of the anti-forgery tokens: kept on disk, so users stay logged in
// after a restart of the application (required on shared hosting, where the default key storage is not available)
builder.Services.AddDataProtection()
    .SetApplicationName("CampusLibrary")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataDir, "keys")));

// ---- application services ---------------------------------------------------------------------------------
builder.Services.Configure<LibraryOptions>(builder.Configuration.GetSection("Library"));
builder.Services.AddSingleton<PasswordService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<CirculationService>();
builder.Services.AddScoped<StatsService>();

// ---- MVC, CSRF protection on every POST, authentication, authorization --------------------------------------
builder.Services.AddControllersWithViews(options =>
{
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/error/403";
        options.Cookie.Name = "campuslibrary.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events.OnValidatePrincipal = SessionValidator.ValidateAsync;
    });

// every page needs a logged-in user unless it is marked [AllowAnonymous]
builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// keep accented and typographic characters readable in the HTML source (still HTML-encoded against XSS)
builder.Services.AddWebEncoders(options => options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

var app = builder.Build();

// ---- create the schema and the demo data --------------------------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DbSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<PasswordService>());
}

// ---- HTTP pipeline ---------------------------------------------------------------------------------------------
app.UseExceptionHandler("/error/500");
app.UseStatusCodePagesWithReExecute("/error/{0}");

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
