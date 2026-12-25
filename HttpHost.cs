using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;

namespace BrsApiMcp;

public static class HttpHost
{
    public static async Task RunAsync()
    {
        var builder = WebApplication.CreateBuilder(Array.Empty<string>());

        var port = Environment.GetEnvironmentVariable("PORT");
        var urls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS");
        if (!string.IsNullOrWhiteSpace(port) && string.IsNullOrWhiteSpace(urls))
        {
            urls = $"http://0.0.0.0:{port}";
        }

        builder.WebHost.UseUrls(string.IsNullOrWhiteSpace(urls) ? "http://localhost:5099" : urls);

        builder.Services.AddBrsApiServices();
        builder.Services
            .AddMcpServer()
            .WithHttpTransport()
            .WithToolsFromAssembly();

        var app = builder.Build();

        app.MapGet("/", () => Results.Text(
            "BrsApi MCP server is running. Connect an MCP client to /mcp and send your BrsApi key via the X-BrsApi-Key header."));

        app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

        app.MapMcp("/mcp");

        await app.RunAsync();
    }
}
