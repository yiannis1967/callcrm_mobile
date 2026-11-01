using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CallerIDClient
{
    using System;
    using System.Net.Sockets;
    using System.Text;
    using System.Threading.Tasks;

    /// <MetaDataID>{3db2194e-9bdc-4c6c-8b6b-51a235888221}</MetaDataID>
    public class TcpClientApp
    {
        public async Task StartClient()
        {
            using (var client = new TcpClient())
            {
                await client.ConnectAsync("127.0.0.1", 5000); // Connect to the server
                Console.WriteLine("Connected to the server.");

                using (var stream = client.GetStream())
                {
                    string message = "Hello from the client!";
                    byte[] data = Encoding.UTF8.GetBytes(message);

                    // Send message to the server
                    await stream.WriteAsync(data, 0, data.Length);
                    Console.WriteLine($"Sent: {message}");

                    // Receive response from the server
                    byte[] buffer = new byte[1024];
                    int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                    string response = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    Console.WriteLine($"Received: {response}");
                }
            }
        }
    }

}
