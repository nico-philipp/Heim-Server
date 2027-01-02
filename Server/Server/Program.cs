using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Schuldenbuch.Core.Interfaces;
using Schuldenbuch.Core.Services;
using Server.Services;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Weather.Services;
using Weather.Interfaces;

// =====================================================================
// 0. VORAB: Datenordner anlegen
// Hier liegen Laufzeitdaten wie keepalive.txt. Der Ordner liegt neben der Anwendung.
// =====================================================================
var contentRoot = AppContext.BaseDirectory;
var dataFolder = Path.Combine(contentRoot, "Data");

try
{
    Directory.CreateDirectory(dataFolder);
}
catch (Exception ex)
{
    // Meist ein Rechteproblem (UnauthorizedAccessException)
    Console.WriteLine("KRITISCH: Konnte Datenordner nicht erstellen: " + ex.Message);
}

var builder = WebApplication.CreateBuilder(args);

// =====================================================================
// 1. KESTREL (Netzwerk)
// Port 5150 im Development, sonst 5149. Der Cloudflare-Tunnel verbindet sich mit diesem Port.
// =====================================================================
builder.WebHost.ConfigureKestrel(options =>
{
    var port = builder.Environment.EnvironmentName == "Development" ? 5150 : 5149;
    options.ListenAnyIP(port);
});

// =====================================================================
// 2. CORS
// Erlaubt nur die Frontend-Domain. AllowCredentials ist nötig, damit das Refresh-Cookie
// bei Anfragen mitgeschickt wird.
// =====================================================================
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowPWA", policy =>
    {
        policy.WithOrigins(
        "https://finanzen.pottanker.de",
        "https://www.finanzen.pottanker.de",
        "https://weather.pottanker.de",
        "https://www.weather.pottanker.de")
    .AllowAnyMethod()
    .AllowAnyHeader()
    .WithExposedHeaders("Retry-After")
    .AllowCredentials();
    });
});

// =====================================================================
// 3. RATE-LIMIT
// Begrenzt Anfragen pro IP. Die echte IP kommt aus dem Header CF-Connecting-IP,
// der aber nur bei Verbindungen vom lokalen cloudflared akzeptiert wird.
// =====================================================================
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
    options.RejectionStatusCode = 429;

    // Antwort bei abgelehnter Anfrage (mit Wartezeit, falls bekannt)
    options.OnRejected = async (context, cancellationToken) =>
    {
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

    // Globales Limit für alle Endpunkte: 100 Anfragen pro Minute und IP
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(GetClientIp(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 100,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    // Strenges Limit für Login, Registrierung, Passwort-Endpunkte: 5 Anfragen pro Minute und IP
    options.AddPolicy("LoginPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(GetClientIp(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

// =====================================================================
// 4. DATENBANK
// PostgreSQL, Verbindung aus appsettings (DefaultConnection).
// Der DbContext ist Transient, damit jede Anfrage eine eigene Instanz bekommt.
// =====================================================================
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection fehlt in appsettings.");

connectionString = connectionString.Replace("{ContentRoot}", contentRoot);

builder.Services.AddDbContext<Server.Database.SchuldenbuchContext>(options =>
    options.UseNpgsql(connectionString), ServiceLifetime.Transient);

builder.Services.AddScoped<ISchuldenbuchDatabase, Server.Database.SchuldenbuchRepository>();

// =====================================================================
// 5. DIENSTE (Dependency Injection)
// =====================================================================

// Fachlogik: Personen, Schulden, Finanzen, Konto
builder.Services.AddScoped<IPersonService, PersonService>();
builder.Services.AddScoped<IDebtService, DebtService>();
builder.Services.AddScoped<IFinanceService, FinanceService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddScoped<RefreshTokenService>();
builder.Services.AddScoped<IExpenseRepository, Server.Database.ExpenseRepository>();
builder.Services.AddScoped<IExpenseService, ExpenseService>();

// Mail-Versand (Einmal-Passwort, Keepalive)
builder.Services.AddSingleton<IMailService, MailService>();

// Hintergrunddienst: schickt alle 60 Tage die Keepalive-Mail für den Brevo-Schlüssel
builder.Services.AddHostedService<KeepAliveService>();

// Wetter-Dienst inkl. Cache und HTTP-Client
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<IFetchForecastService, FetchForecastService>();

// =====================================================================
// 6. AUTHENTIFIZIERUNG (JWT)
// Access-Tokens sind 15 Minuten gültig. Bei jeder Anfrage wird geprüft:
// - Passt die Versionsnummer (tv) noch? Sonst wurde das Passwort geändert.
// - Existiert der Benutzer noch?
// - Ist ein eingeschränktes Token (Einmal-Passwort) nur für die Passwortänderung benutzt?
// =====================================================================
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("Jwt:Secret fehlt in appsettings.");

var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));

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
        IssuerSigningKey = signingKey,
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            // Eingeschränktes Token: nur die Passwortänderung ist erlaubt
            var scope = context.Principal?.FindFirst("scope")?.Value;
            if (scope == "pwchange" &&
                !context.HttpContext.Request.Path.Equals("/api/Auth/change-password", StringComparison.OrdinalIgnoreCase))
            {
                context.Fail("Passwortänderung erforderlich.");
                return;
            }

            var userIdClaim = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var versionClaim = context.Principal?.FindFirst("tv")?.Value;

            if (!int.TryParse(userIdClaim, out var userId) || versionClaim == null)
            {
                context.Fail("Ungültiges Token.");
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<Server.Database.SchuldenbuchContext>();
            var user = await db.Users.FindAsync(userId);

            // Ungültig, wenn der Benutzer nicht mehr existiert oder die Versionsnummer nicht mehr passt
            if (user == null || user.TokenVersion.ToString() != versionClaim)
            {
                context.Fail("Token wurde widerrufen.");
            }
        }
    };
});

builder.Services.AddControllers();
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery();

// =====================================================================
// 7. APP AUFBAUEN
// Die Reihenfolge der Middleware ist wichtig. Sie wird von oben nach unten ausgeführt.
// =====================================================================
var app = builder.Build();

// 7.1 Fehlerbehandlung (nur außerhalb von Development)
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

// 7.2 Statische Dateien und Antiforgery
app.UseAntiforgery();
app.MapStaticAssets();

// 7.3 Swagger nur in Development
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 7.4 CORS, dann Authentifizierung, dann Autorisierung
// CORS muss vor Authentifizierung und Controllern stehen.
app.UseCors("AllowPWA");
app.UseAuthentication();
app.UseAuthorization();

// 7.5 Fehlerseite für unbekannte Routen
// Muss hinter der Authentifizierung stehen, sonst wird 401 zu 404.
app.UseStatusCodePagesWithReExecute("/not-found");

// 7.6 Rate-Limit und Controller
app.UseRateLimiter();
app.MapControllers();

app.Run();
