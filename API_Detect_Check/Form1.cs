using AForge.Video;
using AForge.Video.DirectShow;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace API_Detect_Check
{
    public partial class Form1 : Form
    {
        FilterInfoCollection videoDevices;
        VideoCaptureDevice videoSource;
        public Form1()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (comboBox1.SelectedIndex < 0) return;

            videoSource = new VideoCaptureDevice(videoDevices[comboBox1.SelectedIndex].MonikerString);
            videoSource.NewFrame += videoSource_NewFrame;
            videoSource.Start();
        }
        private void videoSource_NewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            Bitmap bitmap = (Bitmap)eventArgs.Frame.Clone();
            pictureBox1.Image = bitmap;
        }
        private void Form1_Load(object sender, EventArgs e)
        {
            videoDevices = new FilterInfoCollection(FilterCategory.VideoInputDevice);

            foreach (FilterInfo device in videoDevices)
            {
                comboBox1.Items.Add(device.Name);
            }

            if (comboBox1.Items.Count > 0)
                comboBox1.SelectedIndex = 0;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (videoSource != null && videoSource.IsRunning)
            {
                videoSource.SignalToStop();
                videoSource.WaitForStop();
            }
        }

        private async Task ProcessImage(Bitmap bmp)
        {
            var url = txtDetectAPI.Text;

            using (var client = new HttpClient())
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                ms.Seek(0, SeekOrigin.Begin);

                var content = new MultipartFormDataContent();
                content.Add(new ByteArrayContent(ms.ToArray()), "image", "frame.jpg");

                var response = await client.PostAsync(url, content);
                var json = JObject.Parse(await response.Content.ReadAsStringAsync());

                // decode base64 image
                string img64 = json["image"].ToString();
                byte[] imgBytes = Convert.FromBase64String(img64);

                using (var msImg = new MemoryStream(imgBytes))
                {
                    pictureBox2.Image = Image.FromStream(msImg);   // ✔️ เปลี่ยนเป็น pb2
                }

                // detections
                textBox1.Clear();
                foreach (var det in json["detections"])
                {
                    string cls = det["class"].ToString();
                    string pos = $"({det["x"]},{det["y"]}) W:{det["w"]} H:{det["h"]}";
                    textBox1.AppendText($"{cls} {pos}\r\n");
                }
            }
        }


        private async Task CheckClipStatus(Bitmap bmp)
        {
            var url = txtStatusAPI.Text;

            using (var client = new HttpClient())
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);

                ms.Seek(0, SeekOrigin.Begin);

                var content = new MultipartFormDataContent();
                content.Add(new ByteArrayContent(ms.ToArray()), "image", "frame.jpg");

                var response = await client.PostAsync(url, content);
                var json = JObject.Parse(await response.Content.ReadAsStringAsync());

                string status = json["status"].ToString();   // "CLIP_Lost" or "CLIP_Found"
                label2.Text = status;
            }
        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            timer1.Start();
        }

        private void txtDetectAPI_TextChanged(object sender, EventArgs e)
        {

        }

        private async void timer1_Tick(object sender, EventArgs e)
        {

            if (pictureBox1.Image == null)
                return;

            Bitmap frame = new Bitmap(pictureBox1.Image);

            await ProcessImage(frame);
            await CheckClipStatus(frame);
        }
    }
}
