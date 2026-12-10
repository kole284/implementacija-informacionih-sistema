using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using KlinikaA1.Api.Controllers;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using FluentValidation;
using KlinikaA1.Api.Greske;
using KlinikaA1.Api.Pozadinski;
using KlinikaA1.Services.Interfaces.Zakazivanja;
using KlinikaA1.Services.Zakazivanja;
using KlinikaA1.Api.Validacija;
using KlinikaA1.DataAccess;
using KlinikaA1.Services.Interfaces.Kes;
using KlinikaA1.Services.Interfaces.Sifarnici;
using KlinikaA1.Services.Kes;
using KlinikaA1.Services.Sifarnici;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using StackExchange.Redis;

// Pomoćna komanda: dotnet run -- --hes-lozinke "nova lozinka"  → ispiše heš za appsettings (Admin:LozinkaHes)
if (args is ["--hes-lozinke", var novaLozinka])
{
    Console.WriteLine(new PasswordHasher<AdminNalog>().HashPassword(new AdminNalog(), novaLozinka));
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    // Enumi u JSON-u kao tekst ("Aktivan"), ne kao broj
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

// Greške → ProblemDetails
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalniHandlerGresaka>();

// Baza
builder.Services.AddDbContext<Context>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("A1Baza")));

// Redis (keš; kasnije i queue)
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!));
builder.Services.AddSingleton<ICacheService, RedisCacheService>();

// Validatori (svi iz assembly-ja)
builder.Services.AddValidatorsFromAssemblyContaining<UslugaZahtevValidator>();

// Šifarnici
builder.Services.AddScoped<IUslugaServis, UslugaServis>();
builder.Services.AddScoped<ILekarServis, LekarServis>();
builder.Services.AddScoped<IRasporedRadaServis, RasporedRadaServis>();
builder.Services.AddScoped<ICenovnikServis, CenovnikServis>();
builder.Services.AddScoped<IOsiguravajucaKucaServis, OsiguravajucaKucaServis>();
builder.Services.AddScoped<IValutaServis, ValutaServis>();

// Paket SK: zakazivanje custom paketa
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ProveraTermina>();
builder.Services.AddScoped<IZakazivanjeServis, ZakazivanjeServis>();
builder.Services.AddScoped<IObradaZahtevaServis, ObradaZahtevaServis>();

// Spoljni web servis – srednji kurs NBS (kurs.resenje.org)
builder.Services.AddHttpClient<IKursServis, KursServis>(c =>
{
    c.BaseAddress = new Uri(builder.Configuration["KursApi:BaseUrl"]!);
    c.Timeout = TimeSpan.FromSeconds(10);
});

// Pozadinski procesi: worker (queue → baza) i outbox publisher (baza → stream za A2)
builder.Services.AddHostedService<ZakazivanjeWorker>();
builder.Services.AddHostedService<OutboxPublisher>();

// Prijava osoblja: kolačić (HttpOnly, SameSite=Lax) nosi ulogu Admin.
// Od .NET 10 kontroleri sa [ApiController] na neprijavljen zahtev vraćaju 401/403, a ne redirect na login stranu.
builder.Services.Configure<AdminNalog>(builder.Configuration.GetSection("Admin"));
builder.Services.AddSingleton<IPasswordHasher<AdminNalog>, PasswordHasher<AdminNalog>>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "klinika.admin";
        o.Cookie.HttpOnly = true;                       // JavaScript ne može da ga pročita (XSS ne krade sesiju)
        o.Cookie.SameSite = SameSiteMode.Lax;           // drugi sajtovi ne mogu da ga pošalju POST-om (CSRF)
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // lokalno je http; iza HTTPS-a postaje Secure
        o.ExpireTimeSpan = TimeSpan.FromHours(8);       // jedna smena
        o.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

// Zaštita od pogađanja lozinke: najviše 5 pokušaja prijave u minuti po IP adresi
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("prijava", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "nepoznato",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
});

// Frontend A1 (Vite dev server) poziva API iz browser-a; AllowCredentials da bi kolačić prijave putovao
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins("http://localhost:3000").AllowAnyMethod().AllowAnyHeader().AllowCredentials()));

var app = builder.Build();

app.UseCors();
app.UseExceptionHandler();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // /openapi/v1.json
    app.MapScalarApiReference();   // /scalar – UI za ručno testiranje

    // U razvoju: primeni migracije i dopuni smene lekara za narednih 60 dana
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<Context>();
    await db.Database.MigrateAsync();
    await RazvojniPodaci.PopuniRasporedAsync(db);
}

app.MapControllers();

app.Run();
