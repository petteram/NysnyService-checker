using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using uPLibrary.Networking.M2Mqtt.Messages;
using uPLibrary.Networking.M2Mqtt;
using System.Timers;
using System.Net.Sockets;


namespace HakkebuServerSender
{
    public class WorkerCode
    {

        public WorkerCode()
        {

            // ... inside your service's code or a relevant method
            Process currentProcess = Process.GetCurrentProcess();
            // To limit to core 0 (first core)
            currentProcess.ProcessorAffinity = new IntPtr(1);

            timer = new System.Timers.Timer();
            timer.Elapsed += new ElapsedEventHandler(OnElapsedTime);
            timer.Interval = 60000; //number in milisecinds
            timer.Enabled = true;
            Connect();
            if (Firstmessage == false && mqttClient2 != null)
            {
                if (mqttClient2.IsConnected)
                {
                    string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    mqttClient2.Publish("HakkebuStatus", Encoding.UTF8.GetBytes(time + ",0"));
                    Thread.Sleep(5000);
                    Firstmessage = true;
                }
            }


        }
        /*
        private void client_ConnectionClosed(object sender, EventArgs e)
        {

            Thread.Sleep(5000);
           // mqttClient2 = new MqttClient("heimhusan.duckdns.org");
            //mqttClient2.ConnectionClosed += client_ConnectionClosed;
            Connect();
            // throw new NotImplementedException();
            //mqttClient2 = new MqttClient("heimhusan.duckdns.org");
        }
        */


        private void OnElapsedTime(object source, ElapsedEventArgs e)
        {

            //Running = true;
            timer.Stop();
            if (mqttClient2 == null)
            {
                Connect();

            }
            else if (!mqttClient2.IsConnected)
            {
                //mqttClient2.Disconnect();
                //  int timeout = mqttClient2.Settings.TimeoutOnConnection;
                Connect();
            }
            else
            {
                string time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                if (Firstmessage == false)
                {
                    mqttClient2.Publish("HakkebuStatus", Encoding.UTF8.GetBytes(time + ",0"));
                    Thread.Sleep(5000);
                    Firstmessage = true;
                }

                time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                mqttClient2.Publish("HakkebuStatus", Encoding.UTF8.GetBytes(time + ",1"));
                Console.WriteLine("Sending message");
            }
            timer.Start();
            // Running = false;            
        }
        public async Task<bool> IsIPAndPortOpen()
        {
            try
            {
                using (var client = new TcpClient())
                {
                    var ct = new CancellationTokenSource(1000).Token;
                    await client.ConnectAsync(MQTTHost, 1883);
                    return true;
                }
            }
            catch
            {
                return false;
            }

        }
        public void Connect()
        {
            //  Connected = false;

            while (!IsIPAndPortOpen().Result)
            {
                Thread.Sleep(2000);
                Console.WriteLine("port is down");

            }
            Thread.Sleep(10000);

            MQTTTask = Task.Run(() =>
            // Task.Factory.StartNew(() =>
            {
                //timer.Stop();
                Console.WriteLine("Trying to connect");

                mqttClient2 = new MqttClient(MQTTHost);

                mqttClient2.ConnectionClosed += OnClientdisconnected;
                try
                {

                    mqttClient2.Connect("HakkebuClient", "BadUte", "Skrimskrom", true, 3000);
                }
                catch
                {
                    Console.WriteLine("Crashed connection");
                }
                Thread.Sleep(2000);
                if (mqttClient2.IsConnected)
                {
                    //Connected = true;
                    timer.Start();
                }
            }).ContinueWith(t =>
            {
                if (t.IsFaulted)
                {
                    Console.WriteLine("Dispose");
                    t.Dispose(); // throw away task and wait for reconnection

                }
            }, TaskContinuationOptions.OnlyOnFaulted);
            //  MQTTTask.Start();
            Thread.Sleep(5000);



            //mqttClient2.Disconnect();
            // mqttClient2.ConnectionClosed -= client_ConnectionClosed;


            //mqttClient2.disopse();

            // Console.Write("connect");

            timer.Start();





        }
        private void OnClientdisconnected(object sender, EventArgs e)
        {
            Console.WriteLine("disconn");
            // mqttClient2.Disconnect();
            //mqttClient2 = null;

            /* int taskID;
             do
             {
                 taskID = Task.WaitAny(templates);
                 if (template[taskID].valid == true)
                 { // <-- example of test for success
                   // stop the remaining task in the template[] array.
                     break;
                 }
                 Task.Factory.
             Task .RemoveAll(x => x.IsCompleted);*/
            Thread.Sleep(10000);

            Connect();
            // throw new NotImplementedException();
        }


        //  private bool Running { get; set; } = false;
        private bool Firstmessage { get; set; } = false;
        private bool Destroy { get; set; } = false;
        private MqttClient mqttClient2 { get; set; }
        private System.Timers.Timer timer { get; set; }
        private Task MQTTTask { get; set; }
        // private bool Connected { get; set; } = false;
        private string MQTTHost { get; set; } = "heimhusan.duckdns.org";

    }
}
