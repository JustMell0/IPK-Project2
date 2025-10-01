namespace IPK25Client;
/// <summary>
/// Base class for all commands.
/// </summary>
public abstract class Cmd
{
    public abstract Task Execute();
}

/// <summary>
/// Class representing an authentication command.
/// </summary>
public class AuthCmd : Cmd
{
    public string Username { get; set; }
    public string Secret { get; set; }
    public string DisplayUsername { get; set; }
    public AuthCmd(string[] args)
    {
        if (args.Length != 3)
        {
            throw new ArgumentException("Invalid arguments count for auth command");
        }
        Username = args[0];
        Secret = args[1];
        DisplayUsername = args[2];
        if (!Grammar.IsValidID(Username))
        {
            throw new ArgumentException("ERROR: Invalid username");
        } else if (!Grammar.IsValidDName(DisplayUsername))
        {
            throw new ArgumentException("ERROR: Invalid display name");
        } else if (!Grammar.IsValidSecret(Secret))
        {
            throw new ArgumentException("ERROR: Invalid secret");
        }
    }
    public override async Task Execute()
    {
        await Console.Out.WriteLineAsync("Executing Auth Command");
    }
}

/// <summary>
/// Class representing a join command.
/// </summary>
public class JoinCmd : Cmd
{
    public string Channel { get; set; }
    public JoinCmd(string[] args)
    {
        if (args.Length != 1)
        {
            throw new ArgumentException("Invalid arguments count for join command");
        }
        Channel = args[0];
        if (!Grammar.IsValidID(Channel))
        {
            throw new ArgumentException("ERROR: Invalid channel name");
        }
    }
    public override async Task Execute()
    {
        await Console.Out.WriteLineAsync("Executing Message Command");
    }
}

/// <summary>
/// Class representing a rename command.
/// </summary>
public class RenameCmd : Cmd
{
    public string NewName { get; set; }
    public RenameCmd(string[] args)
    {

        if (args.Length != 1)
        {
            throw new ArgumentException("Invalid arguments count for rename command");
        }
        NewName = args[0];
        if (!Grammar.IsValidDName(NewName))
        {
            throw new ArgumentException("ERROR: Invalid display name");
        }
    }
    public override async Task Execute()
    {
        await Console.Out.WriteLineAsync("Executing Rename Command");
    }
}

/// <summary>
/// Class representing an exit command.
/// </summary>
public class ExitCmd : Cmd
{
    public ExitCmd()
    {
    }
    public override async Task Execute()
    {
        await Console.Out.WriteLineAsync("Executing Exit Command");
    }
}

/// <summary>
/// Class representing a help command.
/// </summary>
public class HelpCmd : Cmd
{
    public override async Task Execute()
    {
        await Console.Out.WriteLineAsync("Executing Help Command");
    }
}

/// <summary>
/// Factory class for creating command instances.
/// </summary>
public class CmdFactory
{
    public static Cmd CreateCmd(string[] commandType)
    {
        var args = Array.Empty<string>();
        if (commandType.Length > 1)
        {
            args = commandType[1].Split(" ");
        }
        return commandType[0] switch
        {
            "auth" => new AuthCmd(args),
            "join" => new JoinCmd(args),
            "rename" => new RenameCmd(args),
            "exit" => new ExitCmd(),
            "help" => new HelpCmd(),
            _ => throw new ArgumentException("ERROR: Invalid command type"),
        };
    }
}

/// <summary>
/// Class for handling user input.
/// </summary>
/// <param name="client"></param>
public class InputHandler(Client client)
{
    private readonly Client client = client;

    /// <summary>
    /// Main input handling fuction.
    /// </summary>
    /// <returns></returns>
    public async Task<int> Run() {
        while (true) {
            var input = await Console.In.ReadLineAsync();
            if (input == null) {
                await client.ByeAndShutdown();
                break;
            }
            if (IsCmd(input)) {
                var commandArg = input[1..].Split(" ", 2);
                try {
                    Cmd cmd = CmdFactory.CreateCmd(commandArg);
                    await client.Execute(cmd);
                } catch (ArgumentException e) {
                    await Console.Out.WriteLineAsync(e.Message);
                    continue;
                }
            } else {
                if (!Grammar.IsValidContent(input)) {
                    await Console.Out.WriteLineAsync("ERROR: Invalid message content");
                    continue;
                }
                await client.SendMessage(input);
            }
        }
        return 0;
    }
    /// <summary>
    /// Checks if the input is a command.
    /// </summary>
    /// <param name="input"></param>
    /// <returns>True if input is command, otherwise false</returns>
    private static bool IsCmd(string input) {
        return input.StartsWith('/');
    }
}