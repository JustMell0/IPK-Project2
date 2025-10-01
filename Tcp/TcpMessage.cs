namespace IPK25Client.Tcp;
/// <summary>
/// Base class for all messages.
/// </summary>
public abstract class Message
{
}

/// <summary>
/// Class representing a bye message.
/// </summary>
public class ByeMessage : Message
{
    public string From { get; set; }
    public ByeMessage(string args)
    {
        From = args.Split(' ')[1];
        if (!Grammar.IsValidDName(From))
        {
            throw new ArgumentException("Invalid username");
        }
    }
}
/// <summary>
/// Class representing a message.
/// </summary>
public class MsgMessage : Message
{
    public string From { get; set; }
    public string Content { get; set; }
    public MsgMessage(string args)
    {
        var parts = args.Split(' ', 4);
        From = parts[1];
        Content = parts[3];
        if (!Grammar.IsValidDName(From))
        {
            throw new ArgumentException("Invalid username");
        }
        if (!Grammar.IsValidContent(Content))
        {
            throw new ArgumentException("Invalid content");
        }

    }
}

/// <summary>
/// Class representing a reply message.
/// </summary>
public class ReplyMessage : Message
{
    public string Status { get; set; }
    public string Content { get; set; }
    public ReplyMessage(string args)
    {
        var parts = args.Split(' ', 3);
        Status = parts[0];
        Content = parts[2];
        if (Status != "OK" && Status != "NOK")
        {
            throw new ArgumentException("Invalid status");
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
public class ErrorMessage : Message
{
    public string From { get; set; }
    public string Content { get; set; }
    public ErrorMessage(string args)
    {
        From = args.Split(' ')[1];
        Content = args.Split(' ')[3].TrimEnd();
        if (!Grammar.IsValidDName(From))
        {
            throw new ArgumentException("Invalid username");
        }
        if (!Grammar.IsValidContent(Content))
        {
            throw new ArgumentException("Invalid content");
        }
    }
}
/// <summary>
/// Factory class for creating messages.
/// </summary>
public class MessageFactory
{
    public static Message ParseMessage(string data)
    {
        var input = data.Split(' ', 2);
        Message msg = input[0] switch
        {
            "BYE" => new ByeMessage(input[1]),
            "MSG" => new MsgMessage(input[1]),
            "REPLY" => new ReplyMessage(input[1]),
            "ERR" => new ErrorMessage(input[1]),
            _ => throw new ArgumentException("Unknown message type"),
        };
        return msg;
    }
}