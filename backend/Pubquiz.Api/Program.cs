using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.FileProviders;
using Pubquiz.Api;

var builder = WebApplication.CreateBuilder(args);

var contentPath = Path.GetFullPath(builder.Configuration["ContentPath"] ?? "../../content");
var catalog = ContentLoader.Load(contentPath).ToDictionary(c => c.Id);

builder.Services.AddSingleton<IReadOnlyDictionary<string, Category>>(catalog);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<QuizService>();
builder.Services
    .AddSignalR(options => options.AddFilter<QuizExceptionFilter>())
    .AddJsonProtocol(options =>
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

var app = builder.Build();

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(contentPath),
    RequestPath = "/media",
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapHub<QuizHub>("/hub");
app.MapGet("/health", () => "ok");
app.MapFallbackToFile("index.html");

// Fail at startup, not on the first request, if the saved state cannot be loaded.
app.Services.GetRequiredService<QuizService>();
app.Run();
