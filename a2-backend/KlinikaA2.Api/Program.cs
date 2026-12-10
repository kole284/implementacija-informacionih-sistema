using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using KlinikaA2.Api.Dogadjaji;
using KlinikaA2.Api.Podaci;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// Sopstvena baza A2 (šema prilagođena izveštajima) – nema pristup bazi A1
builder.Services.AddDbContext<A2Context>(o => o.UseNpgsql(builder.Configuration.GetConnectionString("A2Baza")));

// Redis: samo za čitanje stream-a događaja iz A1
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ObavestenjaIzvestaja>();
builder.Services.AddScoped<ObradaDogadjaja>();
builder.Services.AddHostedService<DogadjajiConsumer>();

// Frontend A2 (portal) na portu 3001
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins("http://localhost:3001").AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

app.UseCors();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<A2Context>().Database.MigrateAsync();
}

app.MapControllers();

// Automatsko osvežavanje izveštaja: Server-Sent Events.
// Portal otvori jednu konekciju (EventSource) i dobije „osvezi“ čim consumer primeni novi događaj.
app.MapGet("/api/izvestaji/osvezavanja", (ObavestenjaIzvestaja obavestenja, CancellationToken ct) =>
    TypedResults.ServerSentEvents(Osvezavanja(obavestenja, ct)));

app.Run();

static async IAsyncEnumerable<SseItem<DateTime>> Osvezavanja(
    ObavestenjaIzvestaja obavestenja, [EnumeratorCancellation] CancellationToken ct)
{
    var (id, citac) = obavestenja.Pretplati();
    try
    {
        // Prvi signal odmah, da klijent zna da je veza uspostavljena
        yield return new SseItem<DateTime>(DateTime.UtcNow, "povezano");
        while (await citac.WaitToReadAsync(ct))
            while (citac.TryRead(out var vreme))
                yield return new SseItem<DateTime>(vreme, "osvezi");
    }
    finally
    {
        obavestenja.Odjavi(id); // klijent zatvorio stranicu
    }
}
