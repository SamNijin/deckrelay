using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace DeckRelay.Server;

public sealed record HostOptions
{
    public const int DefaultPort = 8765;

    public required IPAddress Address { get; init; }

    public int Port { get; init; } = DefaultPort;

    public string HostName { get; init; } = Environment.MachineName;

    /// <summary>Development only: accepted solely for a synthetic adapter on loopback.</summary>
    public bool AllowPlaintext { get; init; }
}

public enum HostStartFailure
{
    AddressNotAllowed,
    AddressUnavailable,
    PortInUse,
    PortNotAllowed,
}

public sealed class HostStartException(HostStartFailure failure, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public HostStartFailure Failure { get; } = failure;
}

public sealed record LanAddress(string InterfaceName, IPAddress Address);

public static class LanAddresses
{
    /// <summary>Private IPv4 addresses of interfaces that are up, for the operator to choose from.</summary>
    public static IReadOnlyList<LanAddress> Discover() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(network => network.OperationalStatus == OperationalStatus.Up
            && network.NetworkInterfaceType != NetworkInterfaceType.Loopback)
        .SelectMany(network => network.GetIPProperties().UnicastAddresses
            .Where(unicast => IsPrivate(unicast.Address))
            .Select(unicast => new LanAddress(network.Name, unicast.Address)))
        .ToArray();

    public static bool IsPrivate(IPAddress address)
    {
        if (address.AddressFamily != AddressFamily.InterNetwork)
        {
            return false;
        }

        var bytes = address.GetAddressBytes();
        return bytes[0] == 10
            || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31)
            || (bytes[0] == 192 && bytes[1] == 168)
            || (bytes[0] == 169 && bytes[1] == 254);
    }
}
