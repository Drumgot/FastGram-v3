using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;
namespace Client
{
    public partial class frmclient : Form
    {
        UdpClient client;
        Thread receivethread;
        bool Chatting = false;
        public frmclient()
        {
            InitializeComponent();
            btnstop.Enabled = false;
            btnsend.Enabled = false;
            txtInput.Enabled = false;
            btnFile.Enabled = false;
            lblStatus.Text = "Disconnected";
            lblStatus.ForeColor = Color.Red;
        }
        private void btnFile_Click(object sender, EventArgs e)
        {
            if (!Chatting) return;
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Title = "Choose a file to send";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                FileInfo fi = new FileInfo(ofd.FileName);
                if (fi.Length > 40960)
                {
                    MessageBox.Show("The file size is too large. Please try again.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                try
                {
                    byte[] fileBytes = File.ReadAllBytes(ofd.FileName);
                    string base64File = Convert.ToBase64String(fileBytes);
                    string fileName = fi.Name;
                    string message = $"[FILE]|{fileName}|{base64File}";
                    byte[] sendBytes = Encoding.UTF8.GetBytes(message);
                    client.Send(sendBytes, sendBytes.Length, txtIP.Text, int.Parse(txtPort.Text));
                    lstMessage.Items.Add($">> You have sent the file: {fileName}");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error sending file: " + ex.Message);
                }
            }
        }
        private string ShowPasswordDialog()
        {
            Form prompt = new Form()
            {
                Width = 330,
                Height = 160,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Text = "Security Request",
                StartPosition = FormStartPosition.CenterScreen,
                MaximizeBox = false,
                MinimizeBox = false
            };
            Label emojiLabel = new Label() { Text = "🔐", Font = new Font("Segoe UI", 24), Left = 10, Top = 10, Width = 50, Height = 50 };
            Label textLabel = new Label() { Left = 65, Top = 20, Width = 240, Text = "Please enter the server password:" };
            TextBox inputBox = new TextBox() { Left = 65, Top = 45, Width = 225, PasswordChar = '*' };
            Button confirmation = new Button() { Text = "Connect", Left = 190, Width = 100, Top = 80, DialogResult = DialogResult.OK };
            prompt.Controls.Add(emojiLabel); prompt.Controls.Add(textLabel);
            prompt.Controls.Add(inputBox); prompt.Controls.Add(confirmation);
            prompt.AcceptButton = confirmation;
            return prompt.ShowDialog() == DialogResult.OK ? inputBox.Text : null;
        }
        private void btnstart_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Please enter your name.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                string password = ShowPasswordDialog();
                if (password == null) return;
                int port = int.Parse(txtPort.Text);
                client = new UdpClient(0);
                Chatting = true;
                receivethread = new Thread(ReceiveMessages);
                receivethread.IsBackground = true;
                receivethread.Start();
                lstMessage.Items.Add("[+] Connecting...");
                string joinMessage = $"[AUTH]|{txtName.Text}|{password}";
                byte[] joinBytes = Encoding.UTF8.GetBytes(joinMessage);
                client.Send(joinBytes, joinBytes.Length, txtIP.Text, port);
                btnstart.Enabled = false;
                btnsend.Enabled = true;
                btnstop.Enabled = true;
                btnFile.Enabled = true;
                txtIP.Enabled = false;
                txtPort.Enabled = false;
                txtName.Enabled = false;
                txtInput.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("[!] Error: " + ex.Message);
            }
        }
        void ReceiveMessages()
        {
            IPEndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);
            while (Chatting)
            {
                try
                {
                    byte[] receiveBytes = client.Receive(ref remoteEndPoint);
                    string message = Encoding.UTF8.GetString(receiveBytes);
                    this.Invoke(new Action(() =>
                    {
                        if (message.StartsWith("[FAIL]|"))
                        {
                            MessageBox.Show(message.Split('|')[1], "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            btnstop.PerformClick();
                        }
                        else if (message == "[OK]")
                        {
                            lstMessage.Items.Add("[+] Login successful!");
                            lblStatus.Text = "Connected";
                            lblStatus.ForeColor = Color.Green;
                        }
                        else if (message.StartsWith("[KICK]|"))
                        {
                            MessageBox.Show(message.Split('|')[1], "Notification", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            btnstop.PerformClick();
                        }
                        else if (message.StartsWith("[FILE]|"))
                        {
                            string[] parts = message.Split('|');
                            if (parts.Length >= 3)
                            {
                                string fileName = parts[1];
                                string base64Data = parts[2];
                                try
                                {
                                    byte[] fileBytes = Convert.FromBase64String(base64Data);
                                    string savePath = Path.Combine(Application.StartupPath, "Downloads");
                                    if (!Directory.Exists(savePath)) Directory.CreateDirectory(savePath);
                                    string fullPath = Path.Combine(savePath, fileName);
                                    File.WriteAllBytes(fullPath, fileBytes);
                                    lstMessage.Items.Add($"[+] Received file: {fileName} (Saved to Downloads)");
                                }
                                catch { lstMessage.Items.Add($"[!] Error saving file: {fileName}"); }
                            }
                        }
                        else
                        {
                            lstMessage.Items.Add(message);
                        }
                    }));
                }
                catch { }
            }
        }
        private void btnsend_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtInput.Text)) return;
            try
            {
                string ip = txtIP.Text;
                int port = int.Parse(txtPort.Text);
                string message = ">> " + txtName.Text + ": " + txtInput.Text;
                lstMessage.Items.Add(">> You: " + txtInput.Text);
                byte[] sendBytes = Encoding.UTF8.GetBytes(message);
                client.Send(sendBytes, sendBytes.Length, ip, port);
                txtInput.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show("[!] Error: " + ex.Message);
            }
        }
        private void btnstop_Click(object sender, EventArgs e)
        {
            if (!Chatting) return;
            try
            {
                string ip = txtIP.Text;
                int port = int.Parse(txtPort.Text);
                lstMessage.Items.Add("[-] You have left the chat.");
                string outMessage = "[-] User " + txtName.Text + " has left the chat.";
                byte[] outBytes = Encoding.UTF8.GetBytes(outMessage);
                client.Send(outBytes, outBytes.Length, ip, port);
            }
            catch { }
            Chatting = false;
            client.Close();
            btnstart.Enabled = true;
            btnsend.Enabled = false;
            btnstop.Enabled = false;
            btnFile.Enabled = false;
            txtIP.Enabled = true;
            txtPort.Enabled = true;
            txtName.Enabled = true;
            txtInput.Enabled = false;
            lblStatus.Text = "Disconnected";
            lblStatus.ForeColor = Color.Red;
        }
        private void linkabout_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            string about = "FastGram v3.0 Client\n" +
                              "This product was created by Team 2\n\n" +
                              "A messaging product that uses the UDP protocol to transmit internal messages at high speed, without storing data, and completely free of charge.\n\n" +
                              "© 2026 Team 2. All rights reserved.";
            MessageBox.Show(about, "About App", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}