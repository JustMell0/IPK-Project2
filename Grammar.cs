namespace IPK25Client;

/// <summary>
/// Grammar class for the IPK25Client.
/// </summary>
public class Grammar
{
    /// <summary>
    /// Checks if the given username/channel is valid.
    /// </summary>
    /// <param name="username"></param>
    /// <returns></returns>
    public static bool IsValidID(string username)
    {
        return username.Length >= 1 && username.Length <= 20 &&
               username.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '-');
    }
    /// <summary>
    /// Checks if the given display name is valid.
    /// </summary>
    /// <param name="displayName"></param>
    /// <returns></returns>
    public static bool IsValidDName(string displayName)
    {
        return displayName.Length >= 1 && displayName.Length <= 20 &&
               displayName.All(c => c >= 0x21 && c <= 0x7E);
    }
    /// <summary>
    /// Checks if the given secret is valid.
    /// </summary>
    /// <param name="secret"></param>
    /// <returns></returns>
    public static bool IsValidSecret(string secret)
    {
        return secret.Length >= 1 && secret.Length <= 128 &&
            secret.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '-');
    }
    /// <summary>
    /// Checks if the given content is valid.
    /// </summary>
    /// <param name="content"></param>
    /// <returns></returns>
    public static bool IsValidContent(string content)
    {
        return content.Length >= 1 && content.Length <= 60000 &&
            content.All(c => (c >= 0x21 && c <= 0x7E) || c == ' ' || c == '\n');
    }
}