using System.Buffers.Binary;
using System.Net;
using System.Text;
using UClient = System.Net.Sockets.UdpClient;

namespace IPK25Client.Udp;

// TODO: Add set of received messages and check if received
/// <summary>
/// UdpClient class that implements the Client interface.
/// </summary>
public class UdpClient : Client
{

    private readonly UClient client;

    private readonly HashSet<ushort> receivedConfirm = [];
    private ushort MessageId = 0;
    public UdpClient(Config config)
    {
        this.config = config;
        client = new(new IPEndPoint(IPAddress.Any, 0));
    }

    // TODO: Integrate more FSM
    /// <summary>
    /// Main run loop for the UdpClient.
    /// </summary>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public override async Task Run()
    {
        while (true)
        {
            var receivedBytes = await client.ReceiveAsync();
            Message msg;
            try
            {
                msg = MessageFactory.ParseMessage(receivedBytes.Buffer);
            } catch (ArgumentException ex)
            {
                await Console.Out.WriteLineAsync($"ERROR: {ex.Message}");
                await SendConfirm(++MessageId, receivedBytes.RemoteEndPoint);
                //TODO: fix destination address issue
                await SendError($"{ex.Message}");
                Shutdown();
                Environment.Exit(1);
                return;
            }
            try
            {
                switch (msg)
                {
                    case ConfirmMessage confirmMessage:
                        receivedConfirm.Add(confirmMessage.RefID);
                        break;
                    case ReplyMessage replyMessage when currentState is FsmState.Start or FsmState.Auth:
                        var newEndPoint = receivedBytes.RemoteEndPoint;
                        await SendConfirm(replyMessage.MesID, newEndPoint);
                        if (currentState is FsmState.Start)
                        {
                            client.Connect(newEndPoint);
                            currentState = FsmState.Auth;
                        }

                        if (replyMessage.Result == 1)
                        {
                            await Console.Out.WriteLineAsync($"Action Success: {replyMessage.Content}");
                            currentState = FsmState.Open;
                        }
                        else if (replyMessage.Result == 0)
                        {
                            await Console.Out.WriteLineAsync($"Action Failure: {replyMessage.Content}");
                        }

                        break;
                    case ReplyMessage replyMessage when currentState is FsmState.Open:
                        await SendConfirm(replyMessage.MesID);
                        if (replyMessage.Result == 1)
                        {
                            await Console.Out.WriteLineAsync($"Action Success: {replyMessage.Content}");
                        }
                        else if (replyMessage.Result == 0)
                        {
                            await Console.Out.WriteLineAsync($"Action Failure: {replyMessage.Content}");
                        }
                        break;
                    case MsgMessage msgMessage:
                        await SendConfirm(msgMessage.MesID);
                        await Console.Out.WriteLineAsync($"{msgMessage.DisplayName}: {msgMessage.Content}");
                        break;
                    // TODO: Maybe make more sense
                    case ByeMessage byeMessage:
                        IPEndPoint? byeEndPoint = null;
                        if (currentState is FsmState.Start or FsmState.Auth)
                        {
                            byeEndPoint = receivedBytes.RemoteEndPoint;
                        }
                        await SendConfirm(byeMessage.MesID, byeEndPoint);
                        await Console.Out.WriteLineAsync($"BYE {byeMessage.DisplayName}");
                        client.Close();
                        Environment.Exit(0);
                        break;
                    case ErrMessage errorMessage:
                        IPEndPoint? errEndPoint = null;
                        if (currentState is FsmState.Start or FsmState.Auth)
                        {
                            errEndPoint = receivedBytes.RemoteEndPoint;
                        }
                        await SendConfirm(errorMessage.MesID, errEndPoint);
                        await Console.Out.WriteLineAsync($"ERROR FROM {errorMessage.DisplayName}: {errorMessage.Content}");
                        break;
                    case PingMessage pingMessage:
                        await SendConfirm(pingMessage.MesID);
                        break;
                    default:
                        throw new ArgumentException("Unknown message type");
                }
            }
            catch (Exception ex)
            {
                await Console.Error.WriteLineAsync($"[RUN] Error: {ex.Message}");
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
    /// Sends a message and waits for confirmation.
    /// </summary>
    /// <param name="data"></param>
    /// <param name="mesID"></param>
    /// <param name="endPoint"></param>
    /// <returns></returns>
    private async Task SendAndGetConfirm(byte[] data, ushort mesID, IPEndPoint? endPoint = null)
    {
        for (int i = 0; i < config.Retransmissions + 1; i++)
        {
            await client.SendAsync(data, data.Length, endPoint);
            await Task.Delay(config.ConfirmTimeout);
            if (receivedConfirm.Contains(mesID))
            {
                receivedConfirm.Remove(mesID);
                return;
            }
        }
        await Console.Out.WriteLineAsync($"ERROR: Timeout waiting for confirmation for message ID {mesID}");
        Shutdown();
        Environment.Exit(1);
    }
    // TODO: Build messages into MessageFactory
    /// <summary>
    /// Sends a confirmation message.
    /// </summary>
    /// <param name="refId"></param>
    /// <param name="endPoint"></param>
    /// <returns></returns>
    private async Task SendConfirm(ushort refId, IPEndPoint? endPoint = null)
    {
        var confirmBytes = new byte[3];
        confirmBytes[0] = (byte)MessageType.Confirm;
        BinaryPrimitives.WriteUInt16BigEndian(confirmBytes.AsSpan(1, 2), refId);
        await client.SendAsync(confirmBytes, confirmBytes.Length, endPoint);
    }
    /// <summary>
    /// Sends a message to the server.
    /// </summary>
    /// <param name="message"></param>
    /// <returns></returns>
    public override async Task SendMessage(string message)
    {
        if (currentState is not FsmState.Open)
        {
            await Console.Out.WriteLineAsync("ERROR: Auth first");
            return;
        }
        var displayNameBytes = ToBytes(displayName);
        var messageBytes = ToBytes(message);
        var messageData = new byte[3 + displayNameBytes.Length + messageBytes.Length];
        messageData[0] = (byte)MessageType.Msg;
        BinaryPrimitives.WriteUInt16BigEndian(messageData.AsSpan(1, 2), MessageId);
        displayNameBytes.CopyTo(messageData.AsSpan(3));
        messageBytes.CopyTo(messageData.AsSpan(3 + displayNameBytes.Length));

        await SendAndGetConfirm(messageData, MessageId++);
    }


    /// <summary>
    /// Sends the authentication message to the server.
    /// </summary>
    /// <param name="Username"></param>
    /// <param name="Secret"></param>
    /// <param name="DisplayUsername"></param>
    /// <returns></returns>
    private async Task SendAuth(string Username, string Secret, string DisplayUsername)
    {
        try
        {
            if (currentState is not FsmState.Start and not FsmState.Auth)
            {
                await Console.Out.WriteLineAsync("ERROR: Already authenticated");
                return;
            }
            var usernameBytes = ToBytes(Username);
            var secretBytes = ToBytes(Secret);
            var displayUsernameBytes = ToBytes(DisplayUsername);
            var authBytes = new byte[3 + usernameBytes.Length + secretBytes.Length + displayUsernameBytes.Length];
            authBytes[0] = (byte) MessageType.Auth;
            BinaryPrimitives.WriteUInt16BigEndian(authBytes.AsSpan(1, 2), MessageId);
            usernameBytes.CopyTo(authBytes.AsSpan(3));
            displayUsernameBytes.CopyTo(authBytes.AsSpan(3 + usernameBytes.Length));
            secretBytes.CopyTo(authBytes.AsSpan(3 + usernameBytes.Length + displayUsernameBytes.Length));
            await SendAndGetConfirm(authBytes, MessageId++, new IPEndPoint(config.Server, config.Port));
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Error: {ex.Message}");
        }
        displayName = DisplayUsername;
    }
    /// <summary>
    /// Sends the join message to the server.
    /// </summary>
    /// <param name="channel"></param>
    /// <returns></returns>
    private async Task SendJoin(string channel)
    {
        var displayNameBytes = ToBytes(displayName);
        var channelBytes = ToBytes(channel);
        var joinBytes = new byte[3 + channelBytes.Length + displayNameBytes.Length];
        joinBytes[0] = (byte)MessageType.Join;
        BinaryPrimitives.WriteUInt16BigEndian(joinBytes.AsSpan(1, 2), MessageId);
        channelBytes.CopyTo(joinBytes.AsSpan(3));
        displayNameBytes.CopyTo(joinBytes.AsSpan(3 + channelBytes.Length));
        await SendAndGetConfirm(joinBytes, MessageId++);
    }
    /// <summary>
    /// Sends the rename message to the server.
    /// </summary>
    /// <returns></returns>
    private async Task SendBye()
    {
        var displayNameBytes = ToBytes(displayName);
        var byeBytes = new byte[3 + displayNameBytes.Length];
        byeBytes[0] = (byte)MessageType.Bye;
        BinaryPrimitives.WriteUInt16BigEndian(byeBytes.AsSpan(1, 2), MessageId);
        displayNameBytes.CopyTo(byeBytes.AsSpan(3));
        await SendAndGetConfirm(byeBytes, MessageId++);
    }
    /// <summary>
    /// Sends the error message to the server.
    /// </summary>
    /// <param name="error"></param>
    /// <returns></returns>
    private async Task SendError(string error)
    {
        var displayNameBytes = ToBytes(displayName);
        var errorBytes = ToBytes(error);
        var errorData = new byte[3 + displayNameBytes.Length + errorBytes.Length];
        errorData[0] = (byte)MessageType.Err;
        BinaryPrimitives.WriteUInt16BigEndian(errorData.AsSpan(1, 2), MessageId);
        displayNameBytes.CopyTo(errorData.AsSpan(3));
        errorBytes.CopyTo(errorData.AsSpan(3 + displayNameBytes.Length));
        await SendAndGetConfirm(errorData, MessageId++);
    }
    /// <summary>
    /// Sends the help message to the server.
    /// </summary>
    /// <returns></returns>
    private async Task ExitCmd()
    {
        await SendBye();
        client.Close();
    }
    /// <summary>
    /// Converts a string to a byte array.
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    private static byte[] ToBytes(string data)
    {
        var buffer = new byte[Encoding.ASCII.GetByteCount(data) + 1];
        var length = Encoding.ASCII.GetBytes(data, 0, data.Length, buffer, 0);
        buffer[length] = 0;

        return buffer;
    }
    /// <summary>
    /// Shuts down the client and closes the connection.
    /// </summary>
    public override void Shutdown()
    {
        client.Close();
    }
    /// <summary>
    /// Sends the bye command and shuts down the client.
    /// </summary>
    /// <returns></returns>
    public override async Task ByeAndShutdown()
    {
        await ExitCmd();
        client.Close();
    }
}