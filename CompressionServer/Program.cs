using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace CompressionServer
{
    class Program
    {
        private static TcpListener server;
        private const int Port = 8080;

        static void Main(string[] args)
        {
            try
            {
                server = new TcpListener(IPAddress.Any, Port);
                server.Start();
                Console.WriteLine($"[SERVER] Started on port {Port}. Waiting for clients...");

                while (true)
                {
                    
                    TcpClient client = server.AcceptTcpClient();
                    Console.WriteLine($"[SERVER] Client connected from: {client.Client.RemoteEndPoint}");

                  
                    Thread clientThread = new Thread(new ParameterizedThreadStart(HandleClient));
                    clientThread.Start(client);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SERVER ERROR] {ex.Message}");
            }
        }

        private static void HandleClient(object obj)
        {
            TcpClient client = (TcpClient)obj;
            NetworkStream stream = client.GetStream();

            try
            {
               
                byte[] sizeBuffer = new byte[8];
                ReadExactly(stream, sizeBuffer, 8);
                long originalFileSize = BitConverter.ToInt64(sizeBuffer, 0);
                Console.WriteLine($"[SERVER] Receiving file of size: {originalFileSize} bytes");

                
                byte[] fileBuffer = new byte[originalFileSize];
                ReadExactly(stream, fileBuffer, (int)originalFileSize);
                Console.WriteLine("[SERVER] File received successfully. Compressing...");

               
                byte[] compressedData;
                using (MemoryStream outputStream = new MemoryStream())
                {
                    using (GZipStream gzip = new GZipStream(outputStream, CompressionMode.Compress))
                    {
                        gzip.Write(fileBuffer, 0, fileBuffer.Length);
                    }
                    compressedData = outputStream.ToArray();
                }
                Console.WriteLine($"[SERVER] Compression done. New size: {compressedData.Length} bytes");

               
                byte[] compressedSizeBuffer = BitConverter.GetBytes((long)compressedData.Length);
                stream.Write(compressedSizeBuffer, 0, compressedSizeBuffer.Length);

               
                stream.Write(compressedData, 0, compressedData.Length);
                stream.Flush();
                Console.WriteLine("[SERVER] Compressed file sent back to client.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CLIENT ERROR] {ex.Message}");
            }
            finally
            {
                stream.Close();
                client.Close();
                Console.WriteLine("[SERVER] Connection closed with client.\n");
            }
        }

      
        private static void ReadExactly(NetworkStream stream, byte[] buffer, int bytesToRead)
        {
            int totalBytesRead = 0;
            while (totalBytesRead < bytesToRead)
            {
                int read = stream.Read(buffer, totalBytesRead, bytesToRead - totalBytesRead);
                if (read == 0)
                    throw new Exception("Client disconnected prematurely.");
                totalBytesRead += read;
            }
        }
    }
}