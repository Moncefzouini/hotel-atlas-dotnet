// ============================================================================================
//  Fichier      : Hotel.Core/Logging/LogConfig.cs
//  Responsable  : Reda
//  Rôle         : Configure Serilog pour écrire les journaux dans la table Logs de SQL Server.
//  À retenir    : Log.Information(...) / Log.Error(ex, ...) partout ; consultables dans l'écran « Journaux ».
// ============================================================================================
using Hotel.Core.Data;
using Hotel.Core.Entities;
using Serilog;
using Serilog.Configuration;
using Serilog.Core;
using Serilog.Events;

namespace Hotel.Core.Logging;

/// <summary>Configuration Serilog commune : les journaux sont écrits dans la table Logs de la base.</summary>
public static class LogConfig
{
    public static LoggerConfiguration Configure(LoggerConfiguration cfg, string appName, Func<HotelDbContext>? createDb) =>
        WithDatabase(cfg.MinimumLevel.Information()
           .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
           .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
           .Enrich.FromLogContext(), appName, createDb);

    private static LoggerConfiguration WithDatabase(LoggerConfiguration cfg, string appName, Func<HotelDbContext>? createDb) =>
        createDb == null ? cfg : cfg.WriteTo.Sink(new DatabaseLogSink(appName, createDb),
            new BatchingOptions { BatchSizeLimit = 200, BufferingTimeLimit = TimeSpan.FromSeconds(2), QueueLimit = 10_000 });

    public static void Init(string appName, Func<HotelDbContext>? createDb) =>
        Log.Logger = Configure(new LoggerConfiguration(), appName, createDb).CreateLogger();
}

/// <summary>Écrit les événements Serilog par lots dans la table Logs (contexte EF sans journalisation, donc sans boucle).</summary>
public sealed class DatabaseLogSink(string appName, Func<HotelDbContext> createDb) : IBatchedLogEventSink
{
    public async Task EmitBatchAsync(IReadOnlyCollection<LogEvent> batch)
    {
        await using var db = createDb();
        db.Logs.AddRange(batch.Select(e => new LogEntry
        {
            Timestamp = e.Timestamp.LocalDateTime,
            Level = e.Level.ToString(),
            Application = appName,
            Source = e.Properties.TryGetValue("SourceContext", out var src) && src is ScalarValue { Value: string s }
                ? (s.Length > 200 ? s[^200..] : s) : null,
            Message = e.RenderMessage(),
            Exception = e.Exception?.ToString()
        }));
        await db.SaveChangesAsync();
    }

    public Task OnEmptyBatchAsync() => Task.CompletedTask;
}
