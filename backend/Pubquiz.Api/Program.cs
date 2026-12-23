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
builder.Services.AddSingleton<QuizRegistry>();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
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
app.MapGet("/api/quizzes", (QuizRegistry registry) => registry.ListAsync());
app.MapPost("/api/quizzes", async (QuizRegistry registry) => new { (await registry.CreateAsync()).Code });
app.MapGet("/health", () => "ok");
app.MapFallbackToFile("index.html");

// Fail at startup, not on the first request, if the saved quizzes cannot be loaded.
app.Services.GetRequiredService<QuizRegistry>();
app.Run();
