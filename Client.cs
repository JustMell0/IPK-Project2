using IPK25Client.Tcp;
using IPK25Client.Udp;

namespace IPK25Client;

/// <summary>
/// Base class for all clients.
/// </summary>
public abstract class Client
{
    protected string displayName = "unknown";
    protected Config config = null!;
    protected FsmState currentState = FsmState.Start;
    public abstract Task Run();
    public abstract Task Execute(Cmd cmd);
    public abstract Task SendMessage(string message);
    public abstract Task ByeAndShutdown();
    public abstract void Shutdown();
    /// <summary>
    /// Change display name of user.
    /// </summary>
    /// <param name="newName"></param>
    protected void Rename(string newName)
    {
        displayName = newName;
    }
    /// <summary>
    /// Prints help message to user.
    /// </summary>
    /// <returns></returns>
    protected static async Task Help()
    {
        await Console.Out.WriteLineAsync("Available commands:");
        await Console.Out.WriteLineAsync("\t/auth <username> <secret> <displayname>");
        await Console.Out.WriteLineAsync("\t/join <channel>");
        await Console.Out.WriteLineAsync("\t/rename <new_displayname>");
        await Console.Out.WriteLineAsync("\t/help");
        await Console.Out.WriteLineAsync("\t/exit");
    }
}

/// <summary>
/// Factory class for creating clients.
/// </summary>
public class ClientFactory
{
    /// <summary>
    /// Creates a client based on the provided configuration.
    /// </summary>
    /// <param name="config"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public static Client CreateClient(Config config)
    {
        Protocol protocolType = config.ProtocolType;

        if (protocolType == Protocol.TCP)
        {
            return new TcpClient(config);
        }
        else if (protocolType == Protocol.UDP)
        {
            return new UdpClient(config);
        }
        else
        {
            throw new ArgumentException("Unsupported protocol type.");
        }
    }
}
