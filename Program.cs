using System.Net;

namespace IPK25Client;

public enum Protocol {
    TCP,
    UDP,
}

/// <summary>
/// Configuration class for the IPK25Client.
/// </summary>
public class Config {
    public Protocol ProtocolType { get; set; }
    public IPAddress Server { get; set; } = null!;
    public ushort Port { get; set; } = 4567;
    public ushort ConfirmTimeout { get; set; } = 250;
    public ushort Retransmissions { get; set; } = 3;

    /// <summary>
    /// Parses command line arguments and sets the configuration properties.
    /// </summary>
    /// <param name="args"></param>
    /// <exception cref="ArgumentException"></exception>
    public void ParseArgs(string[] args)
    {
        if (args.Length == 0)
        {
            PrintHelp();
        }

        Protocol? protocolType = null;
        IPAddress? server = null;


        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "-t":
                case "--type":
                    if (i + 1 < args.Length)
                    {
                        if (Enum.TryParse<Protocol>(args[++i], true, out var protocol))
                        {
                            protocolType = protocol;
                        }
                        else
                        {
                            throw new ArgumentException("Unsupported protocol type.");
                        }
                    }
                    else
                    {
                        throw new ArgumentException("Missing value for -t option.");
                    }
                    break;
                case "-s":
                case "--server":
                    if (i + 1 < args.Length)
                    {
                        var serverInput = args[++i];
                        if (IPAddress.TryParse(serverInput, out var ip))
                        {
                            if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) // Ensure it's IPv4
                            {
                                server = ip;
                            }
                            else
                            {
                                throw new ArgumentException("Only IPv4 addresses are supported.");
                            }
                        }
                        else
                        {
                            try
                            {
                                var hostEntry = Dns.GetHostEntry(serverInput);
                                // Filter for IPv4 addresses only
                                server = hostEntry.AddressList.FirstOrDefault(addr => addr.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                                         ?? throw new ArgumentException("DNS resolution failed: No IPv4 addresses found.");
                            }
                            catch (Exception ex)
                            {
                                throw new ArgumentException($"DNS resolution failed for '{serverInput}': {ex.Message}");
                            }
                        }
                    }
                    else
                    {
                        throw new ArgumentException("Missing value for -s option.");
                    }
                    break;
                case "-p":
                case "--port":
                    if (i + 1 < args.Length)
                    {
                        if (ushort.TryParse(args[++i], out var port))
                        {
                            Port = port;
                        }
                        else
                        {
                            throw new ArgumentException("Invalid port number.");
                        }
                    }
                    else
                    {
                        throw new ArgumentException("Missing value for -p option.");
                    }
                    break;
                case "-d":
                case "--duration":
                    if (i + 1 < args.Length)
                    {
                        if (ushort.TryParse(args[++i], out var duration))
                        {
                            ConfirmTimeout = duration;
                        }
                        else
                        {
                            throw new ArgumentException("Invalid duration value.");
                        }
                    }
                    else
                    {
                        throw new ArgumentException("Missing value for -d option.");
                    }
                    break;
                case "-r":
                case "--retransmissions":
                    if (i + 1 < args.Length)
                    {
                        if (ushort.TryParse(args[++i], out var retransmissions))
                        {
                            Retransmissions = retransmissions;
                        }
                        else
                        {
                            throw new ArgumentException("Invalid retransmissions value.");
                        }
                    }
                    else
                    {
                        throw new ArgumentException("Missing value for -r option.");
                    }
                    break;
                case "-h":
                case "--help":
                    PrintHelp();
                    break;
                default:
                    throw new ArgumentException($"Unknown option: {args[i]}");
            }
        }
        if (protocolType == null)
        {
            throw new ArgumentException("Protocol type is required.");
        }
        if (server == null)
        {
            throw new ArgumentException("Server address is required.");
        }
        ProtocolType = protocolType.Value;
        Server = server;
    }

    /// <summary>
    /// Prints the help message for the command line arguments.
    /// </summary>
    private static void PrintHelp()
    {
        Console.WriteLine("Usage: IPK25Client [options]");
        Console.WriteLine("Options:");
        Console.WriteLine("  -t, --type\t\tProtocol type (TCP or UDP)");
        Console.WriteLine("  -s, --server\t\tServer address (IP or hostname)");
        Console.WriteLine("  -p, --port\t\tPort number (default: 4567)");
        Console.WriteLine("  -d, --duration\tConfirm timeout in milliseconds (default: 250)");
        Console.WriteLine("  -r, --retransmissions\tNumber of retransmissions (default: 3)");
        Console.WriteLine("  -h, --help\t\tShow this help message and exit");
        Environment.Exit(0);
    }
}

/// <summary>
/// Main entry point for the Client application.
/// </summary>
static class Program
{
    private static Config config = null!;
    private static Client client = null!;
    /// <summary>
    /// Main method for the Client application.
    /// </summary>
    /// <param name="args"></param>
    /// <returns></returns>
    private static async Task Main(string[] args)
    {
        Console.CancelKeyPress += (sender, e) => {
            client?.ByeAndShutdown();
            Environment.Exit(0);
        };
        try 
        {
            config = new Config();
            config.ParseArgs(args);
            client = ClientFactory.CreateClient(config);
            var inputHandler = new InputHandler(client);
            var client_task = client.Run();
            var input_task = inputHandler.Run();
            Task.WaitAny(input_task, client_task);
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine(ex.Message);
            await client.ByeAndShutdown();
            Environment.Exit(1);
        }
        Environment.Exit(0);
    }
}