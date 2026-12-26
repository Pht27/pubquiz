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
builder.Services.AddSingleton<TemplateStore>();
builder.Services.AddHostedService<Housekeeping>();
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
// Browsers must ask for the page every time, or they keep running the old version after a deployment.
var pageOptions = new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        if (context.File.Name == "index.html") context.Context.Response.Headers.CacheControl = "no-cache";
    },
};
app.UseDefaultFiles();
app.UseStaticFiles(pageOptions);
app.MapHub<QuizHub>("/hub");
app.MapGet("/api/quizzes", (QuizRegistry registry) => registry.ListAsync());
app.MapPost("/api/quizzes", async (QuizRegistry registry) => new { (await registry.CreateAsync()).Code });
app.MapGet("/api/templates", (TemplateStore templates) => templates.Names);
app.MapGet("/health", () => "ok");
app.MapFallbackToFile("index.html", pageOptions);

// Fail at startup, not on the first request, if the saved data cannot be loaded.
app.Services.GetRequiredService<TemplateStore>();
app.Services.GetRequiredService<QuizRegistry>();
app.Run();
