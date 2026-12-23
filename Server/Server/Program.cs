using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Schuldenbuch.Core.Interfaces;
using Schuldenbuch.Core.Services;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Server.Services;


var baseDir = AppDomain.CurrentDomain.BaseDirectory;
var dataFolder = Path.Combine(baseDir, "Data");

// 1. Prüfen, ob der Ordner da ist, wenn nicht: Anlegen
if (!Directory.Exists(dataFolder))
{
    try
    {
        Directory.CreateDirectory(dataFolder);
        Console.WriteLine("Ordner erfolgreich erstellt unter: " + dataFolder);
    }
    catch (Exception ex)
    {
        Console.WriteLine("KRITISCH: Konnte Ordner nicht erstellen! Fehler: " + ex.Message);
        // Hier siehst du sofort, ob es an Rechten liegt (z.B. UnauthorizedAccessException)
    }
}


var builder = WebApplication.CreateBuilder(args);


builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowPWA", policy =>
    {
        policy.WithOrigins(
            "https://finanzen.pottanker.de",
            "https://www.finanzen.pottanker.de"
        )
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials(); // damit das Refresh-Cookie mitgeschickt wird
    });
});

builder.Services.AddControllers(); // Füge die Controller-Services hinzu
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Client-IP für das Rate-Limit. Der CF-Connecting-IP-Header wird nur akzeptiert,
// wenn die Verbindung vom lokalen cloudflared kommt (Loopback). Direkte Verbindungen
// von außen könnten den Header sonst frei fälschen.
static string GetClientIp(HttpContext context)
{
    var remote = context.Connection.RemoteIpAddress;

    if (remote != null && System.Net.IPAddress.IsLoopback(remote))
    {
        var cfIp = context.Request.Headers["CF-Connecting-IP"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(cfIp)) return cfIp;
    }

    return remote?.ToString() ?? "unknown";
}

builder.Services.AddRateLimiter(options =>
{
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = 429;
        context.HttpContext.Response.ContentType = "application/json";

        int? retrySeconds = null;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            retrySeconds = (int)retryAfter.TotalSeconds;
            context.HttpContext.Response.Headers["Retry-After"] = retrySeconds.ToString();
        }

        var body = JsonSerializer.Serialize(new
        {
            detail = retrySeconds.HasValue
                ? $"Zu viele Anfragen. Bitte warte noch {retrySeconds} Sekunden."
                : "Zu viele Anfragen. Bitte versuch es später erneut."
        });

        await context.HttpContext.Response.WriteAsync(body, cancellationToken);
    };

    // Globaler Limiter für alle Endpoints, partitioniert nach IP (via Cloudflare-Header)
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var ip = GetClientIp(context);

        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 100,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });

    // Strikte Policy speziell für Login
    options.AddPolicy("LoginPolicy", context =>
    {
        var ip = GetClientIp(context);

        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });

    options.RejectionStatusCode = 429;
});

builder.WebHost.ConfigureKestrel(options =>
{
    var port = builder.Environment.EnvironmentName == "Development" ? 5150 : 5149;
    options.ListenAnyIP(port); // HTTP
  //
  //options.ListenAnyIP(7033, listenOptions =>
  //  {
  //      listenOptions.UseHttps(); // HTTPS
  //  });
});

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Der ContentRootPath ist der Ordner, von dem aus die Anwendung läuft. Das ist wichtig, damit wir wissen, wo die appsettings.json liegt.
string contenRoot = builder.Environment.ContentRootPath;

// Hier bauen wir den Pfad zur Datenbank zusammen. Das ist wichtig, damit die Anwendung weiß, wo sie die Datenbank findet. In diesem Fall liegt sie im "Data"-Ordner, der im ContentRoot liegt.
string dbFolder = Path.Combine(contenRoot, "Data");
string dbPath = Path.Combine(dbFolder, "heimserver.db");

if(!Directory.Exists(dbFolder))
{
    Directory.CreateDirectory(dbFolder);
}



// 1. Connection String aus der appsettings.json laden
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (connectionString.Contains("{ContentRoot}"))
{
    connectionString = connectionString.Replace("{ContentRoot}", contenRoot);
}

// 2. Den DbContext mit dem Pfad füttern
builder.Services.AddDbContext<Server.Database.SchuldenbuchContext>(options =>
    options.UseNpgsql(connectionString), ServiceLifetime.Transient);
    //options.UseSqlite($"Data Source={dbPath}"), ServiceLifetime.Transient);

builder.Services.AddScoped<Schuldenbuch.Core.Interfaces.ISchuldenbuchDatabase, Server.Database.SchuldenbuchRepository>(); // DI für die Datenbank-Repository-Klasse




builder.Services.AddScoped<IPersonService, PersonService>();

builder.Services.AddScoped<IDebtService, DebtService>();
builder.Services.AddScoped<IFinanceService, FinanceService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddSingleton<IMailService, MailService>();
builder.Services.AddHostedService<Server.Services.KeepAliveService>();
builder.Services.AddScoped<RefreshTokenService>();

// ===== JWT AUTHENTICATION =====
var jwtSecret = builder.Configuration["Jwt:Secret"];

if (string.IsNullOrEmpty(jwtSecret))
{
    throw new InvalidOperationException("Jwt:Secret fehlt in appsettings.json!");
}

var key = Encoding.UTF8.GetBytes(jwtSecret);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            // Eingeschränktes Token (Einmal-Passwort): nur die Passwortänderung ist erlaubt
var scope = context.Principal?.FindFirst("scope")?.Value;
if (scope == "pwchange" &&
    !context.HttpContext.Request.Path.Equals("/api/Auth/change-password", StringComparison.OrdinalIgnoreCase))
{
    context.Fail("Passwortänderung erforderlich.");
    return;
}
            var userIdClaim = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var versionClaim = context.Principal?.FindFirst("tv")?.Value;

            if (!int.TryParse(userIdClaim, out var userId) || versionClaim == null)
            {
                context.Fail("Ungültiges Token.");
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<Server.Database.SchuldenbuchContext>();
            var user = await db.Users.FindAsync(userId);

            // Ungültig, wenn der User nicht mehr existiert oder die Versionsnummer nicht mehr passt
            if (user == null || user.TokenVersion.ToString() != versionClaim)
            {
                context.Fail("Token wurde widerrufen.");
            }
        }
    };
});

builder.Services.AddAuthorization();

var app = builder.Build();

// 1. Basis-Sicherheits- & Fehler-Handling
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}


//app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();

// 2. Swagger (Nur im Dev-Modus)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 3. CORS (MUSS zwingend vor dem Routing und den Controllern kommen!)
app.UseCors("AllowPWA");
app.UseAuthentication();
app.UseAuthorization();

app.UseStatusCodePagesWithReExecute("/not-found");

app.UseRateLimiter();  
// 5. API-Controller (Aus der IF-Bedingung befreit, damit sie immer greifen)
app.MapControllers();

app.Run();
