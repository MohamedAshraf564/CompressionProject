using System;
using System.IO;
using System.Net.Sockets;
using System.Windows.Forms;

namespace CompressionProject
{
    public partial class Form1 : Form
    {
        private const string ServerIP = "127.0.0.1";
        private const int ServerPort = 8080;

        public Form1()
        {
            InitializeComponent();
        }

      
        private void btnBrowse_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "Select a file to compress";

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                txtFilePath.Text = openFileDialog.FileName;
                lblStatus.Text = "File selected. Ready to compress.";
            }
        }

       
        private void btnCompress_Click(object sender, EventArgs e)
        {
            string filePath = txtFilePath.Text;

            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                MessageBox.Show("Please select a valid file first!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnCompress.Enabled = false;
            lblStatus.Text = "Connecting to server...";

            try
            {
                
                using (TcpClient client = new TcpClient(ServerIP, ServerPort))
                using (NetworkStream stream = client.GetStream())
                {
                    lblStatus.Text = "Sending file headers...";

                    byte[] fileData = File.ReadAllBytes(filePath);
                    long fileSize = fileData.Length;

                   
                    byte[] sizeBuffer = BitConverter.GetBytes(fileSize);
                    stream.Write(sizeBuffer, 0, sizeBuffer.Length);

                    
                    lblStatus.Text = "Uploading file...";
                    stream.Write(fileData, 0, fileData.Length);
                    stream.Flush();

                  
                    lblStatus.Text = "Waiting for compressed data...";
                    byte[] compressedSizeBuffer = new byte[8];
                    ReadExactly(stream, compressedSizeBuffer, 8);
                    long compressedFileSize = BitConverter.ToInt64(compressedSizeBuffer, 0);

                   
                    byte[] compressedData = new byte[compressedFileSize];
                    ReadExactly(stream, compressedData, (int)compressedFileSize);

                    SaveFileDialog saveFileDialog = new SaveFileDialog();
                    saveFileDialog.Filter = "GZip Files (*.gz)|*.gz";
                    saveFileDialog.FileName = Path.GetFileName(filePath) + ".gz";

                    if (saveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        File.WriteAllBytes(saveFileDialog.FileName, compressedData);
                        lblStatus.Text = $"Success! Compressed from {fileSize} to {compressedFileSize} bytes.";
                        MessageBox.Show("File compressed and saved successfully!", "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        lblStatus.Text = "File received but saving was cancelled.";
                    }
                }
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Error during communication.";
                MessageBox.Show($"An error occurred: {ex.Message}", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnCompress.Enabled = true;
            }
        }

        private static void ReadExactly(NetworkStream stream, byte[] buffer, int bytesToRead)
        {
            int totalBytesRead = 0;
            while (totalBytesRead < bytesToRead)
            {
                int read = stream.Read(buffer, totalBytesRead, bytesToRead - totalBytesRead);
                if (read == 0)
                    throw new Exception("Server closed connection unexpectedly.");
                totalBytesRead += read;
            }
        }

       
    }
}