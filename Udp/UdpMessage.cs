using System.Buffers.Binary;
using System.Text;

namespace IPK25Client.Udp;

/// <summary>
/// Base class for all messages.
/// </summary>
public abstract class Message
{
    public MessageType Type {get; set;}
}

/// <summary>
/// Enum for message types.
/// </summary>
public enum MessageType
{
    Confirm = 0x00,
    Reply = 0x01,
    Auth = 0x02,
    Join = 0x03,
    Msg = 0x04,
    Ping = 0xFD,
    Err = 0xFE,
    Bye = 0xFF
}

/// <summary>
/// Class representing a confirm message.
/// </summary>
public class ConfirmMessage : Message
{
    public ushort RefID { get; set; }
    public ConfirmMessage(ushort refID)
    {
        Type = MessageType.Confirm;
        RefID = refID;
    }
}

/// <summary>
/// Class representing a reply message.
/// </summary>
public class ReplyMessage : Message
{
    public ushort MesID { get; set; }
    public ushort Result { get; set; }
    public ushort RefID { get; set; }
    public string Content { get; set; }
    public ReplyMessage(ushort mesID, ushort result, ushort refID, string content)
    {
        Type = MessageType.Reply;
        MesID = mesID;
        Result = result;
        RefID = refID;
        Content = content;
        if (Result != 0 && Result != 1)
        {
            throw new ArgumentException("Invalid result");
        }
        if (!Grammar.IsValidContent(Content))
        {
            throw new ArgumentException($"Invalid content");
        }
    }
}

/// <summary>
/// Class representing an authentication message.
/// </summary>
public class AuthMessage : Message
{
    public ushort MesID { get; set; }
    public string Username { get; set; }
    public string DisplayUsername { get; set; }
    public string Secret { get; set; }
    public AuthMessage(ushort mesID, string username, string displayUsername, string secret)
    {
        Type = MessageType.Auth;
        Username = username;
        DisplayUsername = displayUsername;
        Secret = secret;
        if (!Grammar.IsValidID(Username))
        {
            throw new ArgumentException("Invalid username");
        }
        if (!Grammar.IsValidDName(DisplayUsername))
        {
            throw new ArgumentException("Invalid display name");
        }
        if (!Grammar.IsValidSecret(Secret))
        {
            throw new ArgumentException("Invalid secret");
        }
    }
}

/// <summary>
/// Class representing a join message.
/// </summary>
public class JoinMessage : Message
{
    public ushort MesID { get; set; }
    public string Channel { get; set; }
    public string DisplayName { get; set; }
    public JoinMessage(ushort mesID, string channel, string displayName)
    {
        Type = MessageType.Join;
        MesID = mesID;
        Channel = channel;
        DisplayName = displayName;
        if (!Grammar.IsValidID(Channel))
        {
            throw new ArgumentException("Invalid channel name");
        }
        if (!Grammar.IsValidDName(DisplayName))
        {
            throw new ArgumentException("Invalid display name");
        }
    }
}

/// <summary>
/// Class representing a message.
/// </summary>
public class MsgMessage : Message
{
    public ushort MesID { get; set; }
    public string DisplayName { get; set; }
    public string Content { get; set; }
    public MsgMessage(ushort mesID, string displayName, string content)
    {
        Type = MessageType.Msg;
        MesID = mesID;
        DisplayName = displayName;
        Content = content;
        if (!Grammar.IsValidDName(DisplayName))
        {
            throw new ArgumentException("Invalid display name");
        }
        if (!Grammar.IsValidContent(Content))
        {
            throw new ArgumentException("Invalid content");
        }
    }
}

/// <summary>
/// Class representing an error message.
/// </summary>
public class ErrMessage : Message
{
    public ushort MesID { get; set; }
    public string DisplayName { get; set; }
    public string Content { get; set; }
    public ErrMessage(ushort mesID, string displayName, string content)
    {
        Type = MessageType.Err;
        MesID = mesID;
        DisplayName = displayName;
        Content = content;
    }
}

/// <summary>
/// Class representing a goodbye message.
/// </summary>
public class ByeMessage : Message
{
    public ushort MesID { get; set; }
    public string DisplayName { get; set; }
    public ByeMessage(ushort mesID, string displayName)
    {
        Type = MessageType.Bye;
        MesID = mesID;
        DisplayName = displayName;
    }
}

/// <summary>
/// Class representing a ping message.
/// </summary>
public class PingMessage : Message
{
    public ushort MesID { get; set; }
    public PingMessage(ushort mesID)
    {
        Type = MessageType.Ping;
        MesID = mesID;
    }
}

/// <summary>
/// Factory class for creating messages.
/// </summary>
public static class MessageFactory
{
    /// <summary>
    /// Parses a byte array into a message object.
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    public static Message ParseMessage(byte[] data)
    {
        Message msg;
        switch ((MessageType) data[0])
        {
            case MessageType.Confirm:
                msg = new ConfirmMessage(BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(1)));
                break;
            case MessageType.Reply:
                var mesID = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(1, 2));
                var result = data[3];
                var refID = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(4, 2));
                var content = BytesToString(data, 6);
                msg = new ReplyMessage(mesID, result, refID, content);
                break;
            case MessageType.Msg:
                var msgID = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(1, 2));
                var displayName = BytesToString(data, 3);
                var messageContent = BytesToString(data, 3 + displayName.Length);
                msg = new MsgMessage(msgID, displayName, messageContent);
                break;
            case MessageType.Err:
                var errID = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(1, 2));
                var errDisplayName = BytesToString(data, 3);
                var errContent = BytesToString(data, 3 + errDisplayName.Length);
                msg = new ErrMessage(errID, errDisplayName, errContent);
                break;
            case MessageType.Bye:
                var byeID = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(1, 2));
                var byeDisplayName = BytesToString(data, 3);
                msg = new ByeMessage(byeID, byeDisplayName);
                break;
            case MessageType.Ping:
                var pingID = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(1, 2));
                msg = new PingMessage(pingID);
                break;
            default:
                throw new ArgumentException("Unknown message type");
        }
        return msg;
    }
    /// <summary>
    /// Converts a byte array to a string, starting from a given index.
    /// </summary>
    /// <param name="bytes"></param>
    /// <param name="start"></param>
    /// <returns></returns>
    private static string BytesToString(byte[] bytes, int start)
    {
        var shortByteArray = bytes[start] == 0x00 ? bytes[++start..] : bytes[start..];
        var length = Array.IndexOf(shortByteArray, (byte)0x00);
        length = length == -1 ? shortByteArray.Length - 1 : length + 1;

        return Encoding.ASCII.GetString(shortByteArray, 0, length).Trim('\0');
    }
}