using GameEngine.Data;
using Microsoft.EntityFrameworkCore;
using Weckest.Game;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    // Native gRPC for RoomEngine
    options.ListenLocalhost(5097, listen =>
    {
        listen.Protocols = HttpProtocols.Http2;
    });

    // gRPC-Web for the browser dashboard
    options.ListenLocalhost(5098, listen =>
    {
        listen.Protocols = HttpProtocols.Http1;
    });
});

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var connectionString =
    builder.Configuration.GetConnectionString("Database") ??
    throw new InvalidOperationException("GameDatabase connection string is missing.");


builder.Services.AddSingleton<ProtoManager>(_ =>
{
    var files = new[]
    {
        Weckest.Game.GameReflection.Descriptor,
        HardwareReflection.Descriptor
    };

    return new ProtoManager(
        () => new SqliteConnection(connectionString), files);
});

builder.Services.AddGrpc();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Dashboard", policy =>
    {
        policy
            .WithOrigins("http://localhost:5221")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders(
                "Grpc-Status",
                "Grpc-Message",
                "Grpc-Encoding",
                "Grpc-Accept-Encoding"
            );
    });
});

builder.Services.AddGrpcClient<RoomEngineService.RoomEngineServiceClient>(options =>
{
    options.Address = new Uri("http://localhost:5003");
});

string schemaPath = Path.Combine(
    AppContext.BaseDirectory,
    "Database",
    "Generated",
    "schema.sql");

string databasePath = Path.Combine(
    builder.Environment.ContentRootPath,
    "Data",
    "app.db");

if (args.Contains("generate-schema"))
{
    ProtoSchemaGenerator.Generate(
        new[]
        {
            GameReflection.Descriptor,
            RoomengineReflection.Descriptor
        },
        schemaPath
    );

    return;
}

DatabaseInitializer.Initialize(databasePath, schemaPath);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("Dashboard");

app.UseGrpcWeb();

app.MapGrpcService<GameGrpcService>()
    .EnableGrpcWeb()
    .RequireCors("Dashboard");

app.Run();