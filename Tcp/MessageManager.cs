using System.Net.Sockets;
using System.Text;
using TClient = System.Net.Sockets.TcpClient;

namespace IPK25Client.Tcp;

/// <summary>
/// Class that manages the message queue.
/// </summary>
/// <param name="client"></param>
public class MessageManager(TClient client)
{
    private readonly Queue<string> messageQueue = new();
    private const int BufferSize = 4096;
    private readonly byte[] buffer = new byte[BufferSize];
    private readonly TClient client = client;

    /// <summary>
    /// Reads a message from the TCP stream and manages the message queue.
    /// </summary>
    /// <returns>A string containing the next message.</returns>
    /// <exception cref="Exception">Thrown when an empty message is received.</exception>
    public async Task<string> ReadMessageAsync()
    {
        if (messageQueue.Count > 0)
        {
            return messageQueue.Dequeue();
        }
        var bytesCount = await client.GetStream().ReadAsync(buffer);
        var receivedData = Encoding.UTF8.GetString(buffer, 0, bytesCount);
        if (string.IsNullOrEmpty(receivedData) || bytesCount == 0)
        {
            throw new Exception("Received empty message");
        }
        var messages = receivedData.Split("\r\n");
        foreach (var message in messages)
        {
            if (string.IsNullOrEmpty(message))
            {
                break;
            }
            messageQueue.Enqueue(message);
        }
        return messageQueue.Dequeue();
    }
}