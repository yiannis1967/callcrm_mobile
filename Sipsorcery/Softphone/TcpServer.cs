using SIPSorcery.SoftPhone;
using System;
using System.Configuration;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace SIPSorcery
{
    public class TcpServer
    {
        public static NetworkStream ActiveStream { get; private set; }

        public async Task StartServer(int? port)
        {

            if(port == null)
            {
                port = 5006; // Default port if not specified
            }

            TcpListener listener = new TcpListener(IPAddress.Loopback,  port.Value); // Listen on localhost:5000
            listener.Start();
#if DEBUG
            Console.WriteLine("Server started. Waiting for a connection...");
#endif

            while (true)
            {
                var client = await listener.AcceptTcpClientAsync(); // Accept incoming connection
#if DEBUG
                Console.WriteLine("Client connected.");
#endif

                _ = Task.Run(async () =>
                {
                    using (var stream = client.GetStream())
                    {
                        ActiveStream= stream;
                        byte[] buffer = new byte[1024];
                        int bytesRead;

                        while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                        {
                            string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                            Application.Current.Dispatcher.Invoke(() =>
                            {
                                if (Application.Current.MainWindow == null)
                                    Application.Current.MainWindow = new SoftPhone.SoftPhone();

                                (Application.Current.MainWindow as SIPSorcery.SoftPhone.SoftPhone).DispatchMessage(message);
                                // Update UI or perform any other action with the received message
#if DEBUG
                                Console.WriteLine($"Received: {message}");
#endif
                            });
#if DEBUG
                            Console.WriteLine($"Received: {message}");
#endif

                            // Echo the message back to the client
                            byte[] response = Encoding.UTF8.GetBytes($"Server received: {message}");
                            await stream.WriteAsync(response, 0, response.Length);
                        }
                    }
                    ActiveStream = null;
#if DEBUG
                    Console.WriteLine("Client disconnected.");
#endif

                });
            }
        }
    }
}
