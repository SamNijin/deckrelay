// Development host: the real server over the synthetic adapter, on any OS, without Office or WPF.
// It reads commands from standard input and answers each with one JSON line on standard output.
using System.Globalization;
using System.Net;
using System.Text.Json;
using DeckRelay.Core.Adapters;
using DeckRelay.DevHost;
using DeckRelay.Mock;
using DeckRelay.Server;
using DeckRelay.Server.Serialization;

if (args.Contains("--help"))
{
    Console.WriteLine(DevCommands.Usage);
    return 0;
}

string Option(string name, string fallback)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
}

var adapter = new MockPresentationAdapter();
await using var host = new CompanionHost(adapter);
await host.InitializeAsync(CancellationToken.None);
try
{
    await host.StartAsync(
        new HostOptions
        {
            Address = IPAddress.Parse(Option("--address", "127.0.0.1")),
            Port = int.Parse(Option("--port", "8765"), CultureInfo.InvariantCulture),
            HostName = "[MOCK] DeckRelay dev host",
            AllowPlaintext = args.Contains("--plaintext"),
        },
        CancellationToken.None);
}
catch (Exception exception) when (exception is HostStartException or FormatException)
{
    Console.Error.WriteLine(exception.Message);
    return 2;
}

Console.Error.WriteLine("MOCK HOST: synthetic slides only. Type 'help' for commands.");
var commands = new DevCommands(host, adapter);
await Reply("pair");
while (await Console.In.ReadLineAsync() is { } line)
{
    if (line.Trim() == "quit")
    {
        break;
    }

    await Reply(line);
}

return 0;

async Task Reply(string line)
{
    object reply;
    try
    {
        reply = await commands.RunAsync(line);
    }
    catch (Exception exception) when (exception is FormatException or ArgumentException or InvalidOperationException)
    {
        reply = new { ok = false, message = exception.Message };
    }

    Console.WriteLine(JsonSerializer.Serialize(reply, Protocol.Json));
}
