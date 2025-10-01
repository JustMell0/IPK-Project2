# Documentation for IPK Project 2

- Author: **Dias Tursynbayev**
- Login: xtursyd00

## Table of Contents

- [Table of Contents](#table-of-contents)
- [1. Idea](#idea)
  - [1.1 Getting Started](#getting-started)
- [2. Implementation](#implementation)
  - [2.1 File Structure](#file-structure)
  - [2.2 Protocol Implementation](#protocol-implementation)
    - [2.2.1 TCP Protocol](#tcp-protocol)
    - [2.2.2 UDP Protocol](#udp-protocol)
  - [2.3 FSM States](#fsm-states)
- [3. Testing](#testing)
- [4. Bibliography](#bibliography)

## Idea

The idea was to create a client application for the `IPK25-CHAT` protocol that supports both TCP and UDP protocols, which user can manually choose. The project is driven by FSM approach. User also can edit retransmission count and waiting duration for UDP connection

The implementation focused on:
- Get and set messages simultaneously
- Handle malformed messages
- Handling error cases and retransmissions for UDP protocol

### Getting Started

**Usage:**
```bash
# Get info about flags and their meaning
./ipk25chat-client -h

# TCP Example
./ipk25chat-client -t tcp -s localhost

#UDP Example
./ipkchat-client -t udp -s localhost
```

**Allowed Commands in application:**
- `/auth {username} {secret} {displayName}`
  - Authenticates you with given info to the server
- `/join {channelID}`
  - Allows you to join to another channel inside this server
- `/rename {displayName}`
  - Changes your name
- `/help`
  - Prints all this info
- Extra added one `/exit`
  - Exits from the server
## Implementation

Project follows OO design principles and separated on two main components:
- **User Input Logic**
  - Sending messages
  - Handling user commands
- **Network Logic**
  - Receiving messages
  - Message parsing
  - Also separated into **TCP** and **UDP** layers.

### File Structure

Project has 3 namespaces:
- `IPK25Client`
- `IPK25Client.TCP`
- `IPK25Client.UDP`

Inside `IPK25Client` there are Main functionalities such as:
- **Main** class `Program.cs`
  - Where the application starts
- **Config** class `Program.cs`
  - Where parsing command line arguments
- **Input Handler** class `InputHandler.cs`
  - Handling user input
  - Creating command messages if `/` command is provided
- **Abstract Client** class `Client.cs`
  - Abstract client class for TCP and UDP protocols
- **Client Factory** class `Client.cs`
  - Create client instances for TCP and UDP protocols
- **Grammar** class `Grammar.cs`
  - Define grammar rules for message parsing

Inside `IPK25Client.TCP` there are TCP functionalities such as:
- **TCP Client** class `Tcp.cs`
  - TCP client implementation
- **TCP Message** class `TcpMessage.cs`
  - Used by **TCP client** for parsing messages
- **Message Manager** class `MessageManager.cs`
  - Manages messages to process them one by one

Inside `IPK25Client.UDP` there are UDP functionalities such as:
- **UDP Client** class `Udp.cs`
  - UDP client implementation
- **UDP Message** class `UdpMessage.cs`
  - Used by **UDP client** for parsing messages


### Protocol Implementation
Since the project supports both [TCP](#tcp-protocol) and [UDP](#udp-protocol) protocols, the implementation is a bit different for each protocol.

#### TCP Protocol

Since Transmission Control Protocol (TCP) [RFC9293] is connection-oriented with reliable delivery we don't need to implement any additional mechanisms for error detection and correction.
The TCP variant of `IPK25-CHAT` is textual and uses text-based commands.

**Example:**
```
AUTH {Username} AS {DisplayName} USING {Secret}\r\n
REPLY {"OK"|"NOK"} IS {MessageContent}\r\n
MSG FROM {DisplayName} IS {MessageContent}\r\n
```
As you may notice, each command is terminated with `\r\n` and it helps to separate commands when there are more commands in one segment.

Client application handles commands by using a `MessageManager.cs` buffering each command in `Queue`(FIFO) and processing them in order.

**TCP variant Algorithm:**
- Client is listening for incoming commands
- Parses incoming commands using `TcpMessage.cs`
- Processes commands according to the FSM state.

#### UDP Protocol

The UDP [RFC768] variant of `IPK25-CHAT` is based on binary protocol where:
- First byte is a command identifier
- Next two bytes are a message IDs
- For variables there is Null-terminator

UDP variant implements reliable delivery using:
- Messages ID tracking
- Retransmission mechanism
- Timeout mechanism

### FSM States

FSM has:
- `Start`: Initial state before authentication
- `Auth`: Authenticating with the server
- `Open`: Successfully authenticated and ready to send messages
- `Join`: Joining a specific channel
- `End`: Termination state

States are checked before each command/message sending.

## Testing

First test were made by using netcat `nc`:

Client Side
``` bash
$ dotnet run -- -t tcp -s localhost
/auth user1 secret user1
Action Success: niceeeee
```

Server Side
``` bash
$ nc -lv -p 4567
Connection from 127.0.0.1:57669
AUTH user1 AS user1 USING secret
REPLY OK IS niceeeee
BYE FROM user1
```

After that for UDP especially was used **Discord server** and **Wireshark**:

Client Side:
``` bash
IPK-Project2 ➜ dotnet run -- -t udp -s anton5.fit.vutbr.cz
/auth xtursyd00 8a3bec00-af77-4c05-9b01-26ea3df86469 udp-bobik
Action Success: Authentication successful.
Server: udp-bobik has joined `discord.general` via UDP.
hi
```

Discord Side:
![Discord](./images/udp-discord.png)

Wireshark:
![Wireshark](./images/udp-wireshark.png)

## Bibliography
[RFC9293] Eddy, W. Transmission Control Protocol (TCP) [online]. August 2022. [cited 2025-04-20]. DOI: 10.17487/RFC9293. Available at: https://datatracker.ietf.org/doc/html/rfc9293

[RFC768] Postel, J. User Datagram Protocol [online]. March 1997. [cited 2025-04-20]. DOI: 10.17487/RFC0768. Available at: https://datatracker.ietf.org/doc/html/rfc768
