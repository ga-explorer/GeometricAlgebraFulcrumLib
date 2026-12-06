using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.Blender;

namespace GeometricAlgebraFulcrumLib.Samples.Modeling.Graphics.Blender
{
    public static class Samples
    {
        public static void Example1()
        {
            var controller = new BlenderController();

            try
            {
                controller.StartBlender(runInBackground: false);

                // 1. Stable Rendering Command (Controls the scene)
                Console.WriteLine("Creating a red cube...");
                var cubeParams = new
                {
                    size = 3.5, 
                    x_loc = 5.0, 
                    color_hex = "#FF0000"
                };
                var status = BlenderController.SendCommand("create_colored_cube", cubeParams);
                Console.WriteLine($"Command Status: {status}");
                
                // 2. Fast Image Render Command (Gets data back)
                Console.WriteLine("Rendering image and receiving bytes...");
                var renderedImage = BlenderController.RenderAndGetImage();

                if (renderedImage != null)
                {
                    // Save the received image to verify
                    var outputPath = Path.Combine(Environment.CurrentDirectory, "rendered_output.jpg");
                    renderedImage.Save(outputPath, System.Drawing.Imaging.ImageFormat.Jpeg);
                    Console.WriteLine($"Successfully received and saved image to: {outputPath}");
                }
                else
                {
                    Console.WriteLine("Failed to retrieve rendered image.");
                }

                Console.WriteLine("Press any key to close Blender...");
                Console.ReadKey();

            }
            catch (Exception ex)
            {
                Console.WriteLine($"FATAL ERROR: {ex.Message}");
            }
            finally
            {
                controller.StopBlender();
            }
        }

        public static void Example2()
        {
            SendCommand("create_cube");
        }

        static void SendCommand(string action)
        {
            try
            {
                using TcpClient client = new TcpClient("127.0.0.1", 5000);
                using NetworkStream stream = client.GetStream();

                // Create simple JSON payload
                var payload = new { command = action };
                string jsonString = JsonSerializer.Serialize(payload);
                byte[] data = Encoding.UTF8.GetBytes(jsonString);

                // Send
                stream.Write(data, 0, data.Length);
                Console.WriteLine($"Sent: {jsonString}");

                // Receive Response
                byte[] buffer = new byte[1024];
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                string response = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                Console.WriteLine($"Blender Responded: {response}");
            }
            catch (Exception e)
            {
                Console.WriteLine($"Error: {e.Message}");
                Console.WriteLine("Make sure Blender is running and the script is active!");
            }
        }
    }
}
