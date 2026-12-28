using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography.X509Certificates;
using System.Diagnostics;
using Forge;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
var config = builder.Configuration;
if (int.TryParse(config["PORT"], out var port)) builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
var connection = config.GetConnectionString("Forge") ?? "Host=localhost;Database=praga_v3";
services.AddDbContext<Db>(o => o.UseNpgsql(connection));
var protection = services.AddDataProtection().SetApplicationName("PraGa Test").PersistKeysToDbContext<Db>();
if (!builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(config["Protection:Certificate"])) throw new InvalidOperationException("Configure the data protection certificate.");
if (config["Protection:Certificate"] is string { Length: > 0 } certificate)
    protection.ProtectKeysWithCertificate(X509CertificateLoader.LoadPkcs12(Convert.FromBase64String(certificate), null, X509KeyStorageFlags.EphemeralKeySet));
if (!builder.Environment.IsDevelopment()) builder.Logging.ClearProviders().AddJsonConsole();
services.AddSingleton<Presence>();
services.AddHealthChecks();
services.AddCors(o => o.AddDefaultPolicy(p => { if (config["PublicUrl"] is string origin) p.WithOrigins(origin.TrimEnd('/')).WithHeaders("Content-Type", "X-Forge", "X-Requested-With", "X-SignalR-User-Agent").WithMethods("GET", "POST", "DELETE").AllowCredentials(); }));
services.AddIdentity<Member, IdentityRole>(o =>
{
    o.SignIn.RequireConfirmedEmail = false;
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 10;
    o.Lockout.MaxFailedAccessAttempts = 6;
}).AddEntityFrameworkStores<Db>().AddDefaultTokenProviders();
services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = builder.Environment.IsDevelopment() ? "PraGa.Dev" : "__Host-PraGa";
    o.Cookie.HttpOnly = true;
    o.SlidingExpiration = false;
    o.Events.OnValidatePrincipal = Sessions.Validate;
    o.Cookie.SameSite = SameSiteMode.Strict;
    if (!builder.Environment.IsDevelopment())
        o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.ExpireTimeSpan = TimeSpan.FromDays(14);
    o.Events.OnRedirectToLogin = c => { c.Response.StatusCode = 401; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = c => { c.Response.StatusCode = 403; return Task.CompletedTask; };
});
services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(2));
services.AddAuthorization();
services.AddSignalR();
services.AddOpenApi();
services.AddHttpClient("external", c => { c.Timeout = TimeSpan.FromSeconds(35); c.MaxResponseContentBufferSize = 3000000; })
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
services.AddScoped<Mentor>();
services.AddScoped<Study>();
services.AddScoped<Milestones>();
services.AddSingleton<Daily>();services.AddHostedService(sp=>sp.GetRequiredService<Daily>());
services.AddHostedService<Refresh>();
services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    foreach (var (name, n) in new[] { ("auth", builder.Environment.IsDevelopment() ? 100 : 20), ("api", 200), ("generate", 15) })
        o.AddPolicy(name, c => RateLimitPartition.GetFixedWindowLimiter(c.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? c.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new() { PermitLimit = n, Window = TimeSpan.FromMinutes(1) }));
});
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 6_000_000);
var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    if (string.IsNullOrEmpty(config["RENDER"]))
        app.UseHttpsRedirection();
}
app.UseRouting();
app.UseCors();
app.Use(async (ctx, next) =>
{
    long start = Stopwatch.GetTimestamp();
    try
    {
        await next();
    }
    finally { if (ctx.Request.Path.StartsWithSegments("/api")) app.Services.GetRequiredService<Presence>().Measure(Stopwatch.GetElapsedTime(start).TotalMilliseconds, ctx.Response.StatusCode); }
});
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["Referrer-Policy"] = "no-referrer";
    h["Content-Security-Policy"] = "default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; worker-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'; object-src 'none'; base-uri 'self'; frame-ancestors 'none'; form-action 'self'";
    if (ctx.Request.Headers.Origin.Count > 0 && !app.Environment.IsDevelopment() && ctx.Request.Headers.Origin != config["PublicUrl"] && ctx.Request.Method != "GET")
    {
        ctx.Response.StatusCode = 403;
        return;
    }
    if (ctx.Request.Path.StartsWithSegments("/api"))
    {
        h.CacheControl = "no-store";
        if (ctx.Request.Method != "GET" && ctx.Request.Headers["X-Forge"] != "1")
        {
            ctx.Response.StatusCode = 403;
            return;
        }
    }
    try
    {
        await next();
    }
    catch (Exception ex) when (!ctx.Response.HasStarted)
    {
        if(app.Environment.IsDevelopment()) app.Logger.LogDebug("Failure {Type} {Stack}",ex.GetType().Name,ex.StackTrace);
        var code = ex switch
        {
            InvalidInput or BadHttpRequestException => 400,
            DbUpdateException => 409,
            Npgsql.NpgsqlException e when e.IsTransient => 503,
            UnauthorizedAccessException => 403,
            _ => 500
        };
        if (code >= 409)
            app.Logger.LogError("Request failed {Path} {Type}", ctx.Request.Path, ex.GetType().Name);
        ctx.Response.StatusCode = code;
        await ctx.Response.WriteAsJsonAsync(new
        {
            error = ex is InvalidInput ? ex.Message : code == 409 ? "Data changed. Refresh and try again." : "Unable to process this request."
        });
    }
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.Use(async(ctx,next)=>{
 var path=ctx.Request.Path.Value??"";
 if(ctx.Request.Method!="POST"||!(path.StartsWith("/api/finish/")||path is "/api/profile" or "/api/admin/approval" or "/api/admin/member" or "/api/admin/support" or "/api/account" or "/api/admin/settings")){await next();return;}
 await next();
 if(ctx.Response.StatusCode is >=200 and <300)await app.Services.GetRequiredService<IHubContext<BoardHub>>().Clients.All.SendAsync("changed",DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
});
app.Use((HttpContext c,RequestDelegate next)=>c.RequestServices.GetRequiredService<Milestones>().Run(c,next));
app.MapGet("/health", () => new { status = "ok", version = "V4.0" });
app.MapGet("/ready", async (Db db) => await db.Database.CanConnectAsync() && await db.Catalog.AnyAsync() ? Results.Ok(new { status = "ready", database = "connected" }) : Results.StatusCode(503));
app.MapGroup("/api/auth").RequireRateLimiting("auth").AuthenticationRoutes();
var api = app.MapGroup("/api").RequireAuthorization().RequireRateLimiting("api");
api.ProfileRoutes();
api.LearningRoutes();
api.AdminRoutes();
api.SessionRoutes();
Platform.Routes(app, api);
Studio.Routes(api);
Community.Map(app, api);
Support.Map(api);
Milestones.Map(api);
Daily.Map(api);Editorial.Map(api);
api.MapGet("/admin/coverage",(Db db)=>CatalogV4.Report(db)).RequireAuthorization(p=>p.RequireRole("Admin"));
api.MonitorRoutes();
app.MapHub<BoardHub>("/board", o => { o.LongPolling.PollTimeout = TimeSpan.FromSeconds(12); o.CloseOnAuthenticationExpiration = true; }).RequireAuthorization();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
if (Directory.Exists(app.Environment.WebRootPath)) app.MapFallbackToFile("index.html");
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<Db>();
    for (int retry = 0; ; retry++)
    {
        try
        {
            if (app.Environment.IsDevelopment() || config.GetValue<bool>("Migrate"))
                await db.Database.MigrateAsync();
            if ((await db.Database.GetPendingMigrationsAsync()).Any())
                throw new InvalidOperationException("Migrations required.");
            await using var init = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(5789421)");
            await Seed.Init(scope.ServiceProvider, db, config);
            await Curriculum.Install(db);
            await Tracks.Install(db);
            if(!await db.Publications.AnyAsync(x=>x.Key=="cutover-v4")){
              db.Add(new Publication{Key="cutover-v4",Status="Audit",Data=(await Measurement.Reconcile(db)).Json()});
              await db.SaveChangesAsync();
            }
            await CatalogV4.Install(db);
            await init.CommitAsync();
            break;
        }
        catch (Npgsql.NpgsqlException ex) when (ex.IsTransient && retry < 4) { db.ChangeTracker.Clear(); await Task.Delay(1000 * (retry + 1)); }
    }
}
app.Run();
public partial class Program
{
}
namespace Forge
{
    public class InvalidInput(string msg) : Exception(msg);

    public static class Access
    {
        public static string Uid(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException();
        public static void Check(bool ok, string message)
        {
            if (!ok)
                throw new InvalidInput(message);
        }
    }
}
