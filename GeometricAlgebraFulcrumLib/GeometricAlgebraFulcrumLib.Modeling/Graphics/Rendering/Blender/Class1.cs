using System.Diagnostics;
using System.Drawing;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

// You may need to install the System.Drawing.Common NuGet package for Image handling 

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Blender
{
    #region --- Helper Classes ---

    public class CommandParams
    {
        // Base structure for serializing commands with data
        public string command { get; set; }

        public object data { get; set; }
    }

    public class BlenderClient : IDisposable
    {
        private const string Host = "127.0.0.1";
        private const int Port = 5000;

        public static string SendCommand(string commandName, object parameters = null)
        {
            try
            {
                using var client = new TcpClient(Host, Port);
                using var stream = client.GetStream();

                var payload = new CommandParams { command = commandName, data = parameters };
                var jsonString = JsonSerializer.Serialize(payload);
                var data = Encoding.UTF8.GetBytes(jsonString);

                // Send the command
                stream.Write(data, 0, data.Length);

                // Receive Response (Max 4096 bytes for JSON status)
                var buffer = new byte[4096];
                var bytesRead = stream.Read(buffer, 0, buffer.Length);
                return Encoding.UTF8.GetString(buffer, 0, bytesRead);
            }
            catch (Exception e)
            {
                return JsonSerializer.Serialize(new { status = "network_error", msg = e.Message });
            }
        }

        public static byte[] SendRenderCommandAndGetImage(string commandName = "render_and_send_image")
        {
            try
            {
                using var client = new TcpClient(Host, Port);
                using var stream = client.GetStream();

                var payload = new CommandParams { command = commandName, data = new { } };
                var jsonString = JsonSerializer.Serialize(payload);
                var commandBytes = Encoding.UTF8.GetBytes(jsonString);

                // 1. Send the command to Blender
                stream.Write(commandBytes, 0, commandBytes.Length);

                // 2. Read the 8-byte Length Header (Image size)
                var lengthBuffer = new byte[8];
                var bytesRead = stream.Read(lengthBuffer, 0, 8);

                if (bytesRead != 8)
                    throw new IOException("Failed to read image length header.");

                var imageLength = BitConverter.ToInt64(lengthBuffer, 0);

                // 3. Read the Image Data
                var imageBytes = new byte[imageLength];
                var totalRead = 0;
                while (totalRead < imageLength)
                {
                    var remaining = (int)(imageLength - totalRead);
                    // Read in chunks, as TCP socket doesn't guarantee one read for all data
                    var read = stream.Read(imageBytes, totalRead, remaining); 
                    if (read == 0)
                        break; 
                    totalRead += read;
                }

                if (totalRead != imageLength)
                    throw new IOException($"Image transfer incomplete. Expected {imageLength}, got {totalRead} bytes.");

                return imageBytes;
            }
            catch (Exception e)
            {
                Console.WriteLine($"Image Transfer Error: {e.Message}");
                return null;
            }
        }

        public void Dispose()
        {
             /* TcpClient/NetworkStream handle disposal via using statements */
        }
    }

    #endregion

    #region --- Main Controller ---

    public class BlenderController
    {
        private Process? _blenderProcess;

        // --- CONFIGURATION ---
        private const string BlenderPath = @"C:\Program Files\Blender Foundation\Blender 4.0\blender.exe";
        private const string ScriptPath = @"C:\temp\blender_server.py";
        // ---------------------

        public void StartBlender(bool runInBackground = false)
        {
            Console.WriteLine("Launching Blender...");

            var startInfo = new ProcessStartInfo
            {
                FileName = BlenderPath,
                Arguments = $"--python \"{ScriptPath}\"",
                UseShellExecute = false,
                CreateNoWindow = runInBackground
            };

            if (runInBackground)
            {
                startInfo.Arguments = $"--background {startInfo.Arguments}";
            }

            _blenderProcess = Process.Start(startInfo);
            WaitForServerReady();
        }

        private static void WaitForServerReady()
        {
            using var client = new BlenderClient();
            var retries = 0;
            while (retries < 15) // Try for up to 15 seconds
            {
                try
                {
                    using var testClient = new TcpClient("127.0.0.1", 5000);
                    Console.WriteLine("Server is ready.");
                    return;
                }
                catch (SocketException)
                {
                    Thread.Sleep(1000);
                    retries++;
                }
            }
            throw new TimeoutException("Blender server failed to initialize the socket within the time limit.");
        }

        public void StopBlender()
        {
            using var client = new BlenderClient();
            BlenderClient.SendCommand("quit"); 

            if (_blenderProcess is { HasExited: false })
            {
                _blenderProcess.WaitForExit(5000); // Wait 5 seconds
                if (!_blenderProcess.HasExited)
                {
                    Console.WriteLine("Blender stuck. Force killing process.");
                    _blenderProcess.Kill();
                }
            }
            Console.WriteLine("Blender closed.");
        }

        public static string SendCommand(string commandName, object parameters = null)
        {
            using var client = new BlenderClient();
            return BlenderClient.SendCommand(commandName, parameters);
        }

        public static Image RenderAndGetImage()
        {
            using var client = new BlenderClient();
            var imageBytes = BlenderClient.SendRenderCommandAndGetImage();

            if (imageBytes is { Length: > 0 })
            {
                // Convert the received JPEG/PNG bytes into a System.Drawing.Image object
                using var ms = new MemoryStream(imageBytes);
                return Image.FromStream(ms);
            }
            return null!;
        }
    }

    #endregion

    #region --- Example Usage ---

    class Program
    {
        static void Main(string[] args)
        {
            
        }
    }

    #endregion
}