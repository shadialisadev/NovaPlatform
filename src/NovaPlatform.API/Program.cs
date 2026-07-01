using Serilog;
using StackExchange.Redis;
using Minio;
using Npgsql;
using Microsoft.EntityFrameworkCore;
using NovaPlatform.Infrastructure.Data;
using NovaPlatform.Infrastructure.Data.Seed;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<NovaDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NovaDbContext>();
    await db.Database.MigrateAsync();
    await NovaSeedData.Initialize(db);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", async () =>
{
    var checks = new Dictionary<string, string>();

    try
    {
        await using var conn = new NpgsqlConnection(
            "Host=localhost;Database=novadb;Username=nova;Password=nova123");
        await conn.OpenAsync();
        checks["postgres"] = "OK";
    }
    catch (Exception ex) { checks["postgres"] = ex.Message; }

    try
    {
        var redis = await ConnectionMultiplexer.ConnectAsync("localhost:6379");
        checks["redis"] = redis.IsConnected ? "OK" : "NotConnected";
        redis.Close();
    }
    catch (Exception ex) { checks["redis"] = ex.Message; }

    try
    {
        var minio = new MinioClient()
            .WithEndpoint("localhost:9000")
            .WithCredentials("minioadmin", "minioadmin")
            .Build();
        await minio.ListBucketsAsync();
        checks["minio"] = "OK";
    }
    catch (Exception ex) { checks["minio"] = ex.Message; }

    return Results.Ok(checks);
});

app.Run();
