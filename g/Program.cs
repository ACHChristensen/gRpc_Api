using g.context;
using g;
using Microsoft.EntityFrameworkCore;
using ChatGrpc;
using Grpc.Reflection;
using Grpc.Reflection.V1Alpha;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using g.Services;

Console.WriteLine("🔥 SERVER VERSION 1.0 - NEW BUILD ACTIVE");
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc(options =>
{
    options.Interceptors.Add<GrpcExceptionInterceptor>();
});

builder.Services.AddGrpcReflection();

builder.Services.AddDbContextFactory<PostContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        new MySqlServerVersion(new Version(9, 0, 0))
    ));

builder.Services.AddGrpc(options =>
{
    options.EnableDetailedErrors = true;
});

builder.Services.AddGrpcReflection();

builder.Services.AddDbContextFactory<PostContext>();

builder.Services.AddSingleton<ChatHub>();

builder.Services.AddScoped<IChatRepository, ChatRepository>();
builder.Services.AddScoped<ChatServiceImp>();
builder.Services.AddSingleton<RateLimiter>();

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5068, listenOptions =>
    {
        listenOptions.UseHttps();
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

var app = builder.Build();

app.MapGrpcService<ChatServiceImp>();
app.MapGrpcReflectionService();

app.MapGet("/", () => "gRPC Chat Service Running");

app.Run();
