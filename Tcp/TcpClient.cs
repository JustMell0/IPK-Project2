using System.Net;
using TClient = System.Net.Sockets.TcpClient;

namespace IPK25Client.Tcp;

//TODO: Add support for multisection messages
//TODO: Wait for 5 sec for REPLY

/// <summary>
/// TcpClient class that implements the Client interface.
/// </summary>
public class TcpClient : Client
{
    private readonly TClient client;
    private readonly MessageManager messageManager;

    /// <summary>
    /// Constructor for the TcpClient class.
    /// </summary>
    /// <param name="config"></param>
    public TcpClient(Config config)
    {
        this.config = config;
        client = new (new IPEndPoint(IPAddress.Any, 0));
        messageManager = new MessageManager(client);
    }

    /// <summary>
    /// Main run loop for the TcpClient.
    /// </summary>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    public override async Task Run()
    {
        try 
        {
            await client.ConnectAsync(config.Server, config.Port);
        }
        catch (Exception ex)
        {
            throw new Exception($"ERROR: Unable to connect to server {config.Server}:{config.Port}: {ex.Message}");
        }
        while (true)
        {
            if (!client.Connected)
            {
                break;
            }


            Message msg;
            string input;
            try
            {
                input = await messageManager.ReadMessageAsync();
            } catch (Exception ex)
            {
                throw new Exception($"ERROR: Unable to read message: {ex.Message}");
            }
            try
            {
                msg = MessageFactory.ParseMessage(input);
            } catch (Exception ex)
            {
                await Console.Out.WriteLineAsync($"ERROR: {ex.Message}");
                await SendError($"{ex.Message}");
                Shutdown();
                Environment.Exit(1);
                return;
            }
            switch (msg)
            {
                case MsgMessage msgMessage:
                    await Console.Out.WriteLineAsync($"{msgMessage.From}: {msgMessage.Content}");
                    break;
                case ByeMessage byeMessage:
                    Shutdown();
                    Environment.Exit(0);
                    break;
                case ReplyMessage replyMessage:
                    if (replyMessage.Status == "OK")
                    {
                        await Console.Out.WriteLineAsync($"Action Success: {replyMessage.Content}");
                        if (currentState is FsmState.Auth)
                        {
                            currentState = FsmState.Open;
                        }
                    }
                    else if (replyMessage.Status == "NOK")
                    {
                        await Console.Out.WriteLineAsync($"Action Failure: {replyMessage.Content}");
                    }
                    else
                    {
                        await Console.Error.WriteLineAsync("Unknown reply status");
                    }
                    break;
                case ErrorMessage errorMessage:
                    await Console.Out.WriteLineAsync($"ERROR FROM {errorMessage.From}: {errorMessage.Content}");
                    Shutdown();
                    Environment.Exit(1);
                    break;
                default:
                    await Console.Error.WriteLineAsync("ERROR: Unknown message type");
                    break;
            }
        }
    }
    /// <summary>
    /// Executes the user command.
    /// </summary>
    /// <param name="cmd"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public override async Task Execute(Cmd cmd)
    {
        switch (cmd)
        {
            case AuthCmd authCmd:
                await SendAuth(authCmd.Username, authCmd.Secret, authCmd.DisplayUsername);
                break;
            case JoinCmd joinCmd:
                await SendJoin(joinCmd.Channel);
                break;
            case RenameCmd renameCmd:
                Rename(renameCmd.NewName);
                break;
            case ExitCmd exitCmd:
                await ExitCmd();
                break;
            case HelpCmd helpCmd:
                await Help();
                break;
            default:
                throw new ArgumentException("Unknown command type");
        }
    }
    /// <summary>
    /// Sends the authentication command to the server.
    /// </summary>
    /// <param name="Username"></param>
    /// <param name="Secret"></param>
    /// <param name="DisplayUsername"></param>
    /// <returns></returns>
    private async Task SendAuth(string Username, string Secret, string DisplayUsername)
    {
        if (currentState is not FsmState.Start and not FsmState.Auth) {
            await Console.Out.WriteLineAsync("ERROR: Already authenticated");
            return;
        }
        var authCommand = $"AUTH {Username} AS {DisplayUsername} USING {Secret}\r\n";
        var authBytes = System.Text.Encoding.ASCII.GetBytes(authCommand);
        await client.GetStream().WriteAsync(authBytes);
        displayName = DisplayUsername;
        currentState = FsmState.Auth;
    }
    /// <summary>
    /// Sends the join command to the server.
    /// </summary>
    /// <param name="channel"></param>
    /// <returns></returns>
    private async Task SendJoin(string channel)
    {
        if (currentState is not FsmState.Open) {
            await Console.Out.WriteLineAsync("ERROR: Not in open state");
            return;
        }
        var joinCommand = $"JOIN {channel} AS {displayName}\r\n";
        var joinBytes = System.Text.Encoding.ASCII.GetBytes(joinCommand);
        await client.GetStream().WriteAsync(joinBytes);
    }
    /// <summary>
    /// Sends the bye command to the server.
    /// </summary>
    /// <returns></returns>
    private async Task SendBye()
    {
        var byeCommand = $"BYE FROM {displayName}\r\n";
        var byeBytes = System.Text.Encoding.ASCII.GetBytes(byeCommand);
        await client.GetStream().WriteAsync(byeBytes);
    }
    /// <summary>
    /// Sends the error command to the server.
    /// </summary>
    /// <param name="error"></param>
    /// <returns></returns>
    private async Task SendError(string error)
    {
        var errorCommand = $"ERR FROM {displayName} IS {error}\r\n";
        var errorBytes = System.Text.Encoding.ASCII.GetBytes(errorCommand);
        await client.GetStream().WriteAsync(errorBytes);
    }
    /// <summary>
    /// Exits from the server and closes the client connection.
    /// </summary>
    /// <returns></returns>
    private async Task ExitCmd()
    {
        await SendBye();
        client.Close();
    }

    /// <summary>
    /// Sends a message to the server.
    /// </summary>
    /// <param name="message"></param>
    /// <returns></returns>
    public override async Task SendMessage(string message)
    {
        if (currentState is not FsmState.Open) {
            await Console.Out.WriteLineAsync("ERROR: Auth first");
            return;
        }
        var messageCommand = $"MSG FROM {displayName} IS {message}\r\n";
        var messageBytes = System.Text.Encoding.ASCII.GetBytes(messageCommand);
        await client.GetStream().WriteAsync(messageBytes);
    }

    /// <summary>
    /// Sends the bye command and shuts down the client.
    /// </summary>
    /// <returns></returns>
    public override async Task ByeAndShutdown()
    {
        if (currentState is not FsmState.Start)
            await SendBye();
        client.Close();
        currentState = FsmState.End;
    } 
    /// <summary>
    /// Shuts down the client connection.
    /// </summary>
    /// <returns></returns>
    public override void Shutdown()
    {
        client.Close();
        currentState = FsmState.End;
    }
}