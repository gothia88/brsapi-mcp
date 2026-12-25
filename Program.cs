using BrsApiMcp.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

var httpMode = args.Any(a =>
    a.Equals("--http", StringComparison.OrdinalIgnoreCase) ||
    a.Equals("http", StringComparison.OrdinalIgnoreCase));

if (httpMode)
{
    await BrsApiMcp.HttpHost.RunAsync();
}
else
{
    var builder = Host.CreateApplicationBuilder(Array.Empty<string>());

    // stdio transport uses stdout for MCP messages, so route all logs to stderr.
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);

    BrsApiMcp.ServiceRegistration.AddBrsApiServices(builder.Services);

    builder.Services
        .AddMcpServer()
        .WithStdioServerTransport()
        .WithToolsFromAssembly();

    await builder.Build().RunAsync();
}
