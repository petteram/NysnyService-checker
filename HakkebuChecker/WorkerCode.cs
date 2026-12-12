using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Security.Authentication.ExtendedProtection;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Web;
using uPLibrary.Networking.M2Mqtt;
using uPLibrary.Networking.M2Mqtt.Messages;


namespace HakkebuChecker
{
    public class WorkerCode
    {
        public WorkerCode() 
        {
           // string backintime = DateTime.Now.AddHours(-8).ToString("yyyy-MM-dd HH:mm:ss");
            //EventLog.WriteEntry("Ny_Hakkebuchecker", backintime);

            System.Timers.Timer timer = new System.Timers.Timer();
            timer.Elapsed += new ElapsedEventHandler(OnElapsedTime);
            timer.Interval = 9000; //number in milisecinds900000
            timer.Enabled = true;

            System.Globalization.CultureInfo customCulture = (System.Globalization.CultureInfo)System.Threading.Thread.CurrentThread.CurrentCulture.Clone();
            customCulture.NumberFormat.NumberDecimalSeparator = ".";

            System.Threading.Thread.CurrentThread.CurrentCulture = customCulture;

           // EventLog.WriteEntry("Ny_Hakkebuchecker", "hei");

            string appPath = AppDomain.CurrentDomain.BaseDirectory;
            // string configPath = Path.Combine(appPath, "appsettings.json");

            var configuration = new ConfigurationBuilder()
       .SetBasePath(appPath)
       .AddJsonFile("ConnectionString.json", optional: false, reloadOnChange: false)
       .Build();
            ConnectionString = configuration.GetConnectionString("DefaultConnection");
            ConnectionStringSnow = configuration.GetConnectionString("DefaultConnectionSnow");

            


            // LastReading LastReading = null;
            //messageList = new ObservableCollection<string>();
            // EventLog.WriteEntry("Ny_Hakkebuchecker", "Create mqtt-task");
            StartMQTTcomm();


            Sensors = new List<Sensor>();//reinitilize the sensors list
            GetSensors();

        }
        public bool CheckRowCount()
        {
           // string sql = "SELECT[time]FROM[Snowdata].[dbo].[weather] where time > GETDATE()";
            string sql = @"
        SELECT COUNT([time])
        FROM [Snowdata].[dbo].[weather]
        WHERE [time] > GETDATE()";

            using (SqlConnection connection = new SqlConnection(ConnectionStringSnow))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                connection.Open();

                int count = Convert.ToInt32(command.ExecuteScalar());

                return count < 1400;
            }
        }


        private void OnElapsedTime(object source, ElapsedEventArgs e)
        {   //check if Hakkebu has created reccord in db
            #region   Hakkebu
            string backintime =DateTime.Now.AddHours(-1).ToString("yyyy-MM-dd HH:mm:ss");
            string queryGetlastreportString = "SELECT TOP (1) [Servertime]   ,[InsertTime]   ,[Type]  FROM [HakkebuHeartBeat].[dbo].[HakkebuStatus] where InsertTime > '"+ backintime+"'  order by InsertTime desc ";
            EventLog.WriteEntry("Ny_Hakkebuchecker", queryGetlastreportString);
            using (SqlConnection connection = new SqlConnection(ConnectionString))
            {
                SqlCommand command = new SqlCommand(queryGetlastreportString, connection);
                //command.Parameters.AddWithValue("@tPatSName", "Your-Parm-Value");
                connection.Open();
                SqlDataReader reader = command.ExecuteReader();
                try
                {
                    if (!reader.HasRows) PrepearSendMailHakkebu(LastMessage.ToString("yyyy-MM-dd hh:mm:ss"), "1");
                        /*
                    while (reader.Read())
                    {
                        // string b1 = reader["BattId1"]?.ToString()??"0";
                        //string b2 = reader["BattId2"]?.ToString() ?? "0";

                        int ord = reader.GetOrdinal("locationid");
                        int id = 0;
                        if (!reader.IsDBNull(ord)) id = reader.GetInt16(ord);
                        //  if (Int32.TryParse(reader["locationid"].ToString(), out id)) ;

                        int cal = 2;
                        ord = reader.GetOrdinal("calibration");
                        if (!reader.IsDBNull(ord)) cal = reader.GetInt16(ord);

                        int min = 1;
                        ord = reader.GetOrdinal("MinutesNext");
                        if (!reader.IsDBNull(ord)) min = reader.GetInt16(ord);

                        string tempsensorid = "";
                        ord = reader.GetOrdinal("TempSensor");
                        if (!reader.IsDBNull(ord)) tempsensorid = reader.GetInt16(ord).ToString();

                        int Batid1 = 0;
                        ord = reader.GetOrdinal("BattId1");
                        if (!reader.IsDBNull(ord)) Batid1 = reader.GetInt16(ord);
                        int Batid2 = 0;
                        ord = reader.GetOrdinal("BattId2");
                        if (!reader.IsDBNull(ord)) Batid2 = reader.GetInt16(ord);  //reader["BattId1"] as int? ?? default(int);
                        int Active = 0;
                        ord = reader.GetOrdinal("Active");
                        if (!reader.IsDBNull(ord)) Active = reader.GetInt16(ord);
                        //int Active = Int32.Parse(reader["Active"].ToString());
                        // EventLog.WriteEntry("Service2", " Sensor:"+id.ToString());
                        //  int Active = reader["Active"] as int? ?? default(int);
                        Sensors.Add(new Sensor(reader["location"]?.ToString() ?? "", id, reader["GSMSerial"]?.ToString() ?? "", Batid1, Batid2, cal, min, tempsensorid, Active, ConnectionString));
                        // Console.WriteLine(String.Format("{0}, {1}",
                        // reader["location"], reader["locationid"]));// etc
                        //EventLog.WriteEntry("Service2", "Reading log.");
                    }*/
                }
                finally
                {
                    // Always call Close when done reading.
                    reader.Close();
                }
                connection.Close();


            

            }

            #endregion


            Sensors = new List<Sensor>();//reinitilize the sensors list
            GetSensors();

            foreach (Sensor sensor in Sensors)
            {
                string queryGetsensorsString = "SELECT TOP(1) [inserttime]     ,[actualreading]      ,[locationid]      FROM[Snowdata].[dbo].[nextreadingactual]      where locationid = " + sensor.LocationId.ToString()+ " order by inserttime desc";
                DateTime expectedtime = DateTime.Now;
                DateTime lastsenttime = DateTime.Now;
                using (SqlConnection connection = new SqlConnection(ConnectionStringSnow))
                {
                    SqlCommand command = new SqlCommand(queryGetsensorsString, connection);
                    //command.Parameters.AddWithValue("@tPatSName", "Your-Parm-Value");
                    connection.Open();
                    SqlDataReader reader = command.ExecuteReader();
                    try
                    {

                        while (reader.Read())
                        {
                           
                            int ord =99;
                         
                            

                            ord = reader.GetOrdinal("actualreading");
                            expectedtime = reader.GetDateTime(ord);                          

                        }
                    }
                    finally
                    {
                        // Always call Close when done reading.
                        reader.Close();
                    }
                    connection.Close();
                }


                string queryGetlastsent = "SELECT TOP (1) [locationid],[timeemailsent] FROM [Snowdata].[dbo].[sensoremailalert]  where locationid = " + sensor.LocationId.ToString() + " order by timeemailsent desc";

                using (SqlConnection connection = new SqlConnection(ConnectionStringSnow))
                {
                    SqlCommand command = new SqlCommand(queryGetlastsent, connection);
                    //command.Parameters.AddWithValue("@tPatSName", "Your-Parm-Value");
                    connection.Open();
                    SqlDataReader reader = command.ExecuteReader();
                    try
                    {

                        while (reader.Read())
                        {

                            int ord = 99;

                            

                            ord = reader.GetOrdinal("timeemailsent");
                            lastsenttime = reader.GetDateTime(ord);

                        }
                    }
                    finally
                    {
                        // Always call Close when done reading.
                        reader.Close();
                    }
                    connection.Close();
                }


                DateTime now= DateTime.Now;
                if(lastsenttime<sensor.LastData && sensor.Active && now > expectedtime)
                {
                    SendMail("Sensor "+sensor.LocationName+" har ikke rapportert!", "Sensor ikke rapportert!");
                    string insert = "INSERT INTO [dbo].[sensoremailalert]   ([locationid]  ,[timeemailsent]) VALUES  (" + sensor.LocationId.ToString() + ",GETDATE())";
                    InsertToSql(insert, ConnectionStringSnow);
                }

            }

            if (!IsServiceRunning("NysnyMWTTBath"))
            {
                SendMail("Service'en NysnyMWTTBath går ikke!", "Service stoppet");
            }

            if (!IsServiceRunning("NysnyMQTTSwowCollector"))
            {
                SendMail("Service'en NysnyMQTTSwowCollector går ikke!", "Service stoppet");
            }
            if (!IsServiceRunning("NysnyRoadBaseDept"))
            {
                SendMail("Service'en NysnyRoadBaseDept går ikke!", "Service stoppet");
            }
            if (CheckRowCount())
            {
                SendMail("Værmelding er ikke hentet inn for fremtiden!", "Service stoppet");
            }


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
        private void StartMQTTcomm()
        {
            while (!IsIPAndPortOpen().Result)
            {
                Thread.Sleep(2000);
                Console.WriteLine("port is down");
            }
            Task.Factory.StartNew(() =>
            
            {

                    // mqttClient = new MqttClient("heimhusan.duckdns.org");
                    mqttClient2 = new MqttClient(MQTTHost);
                    mqttClient2.MqttMsgPublishReceived += MqttClient_MqttMsgPublishReceived;
                    mqttClient2.Subscribe(new string[] { "HakkebuStatus" }, new byte[] { MqttMsgBase.QOS_LEVEL_AT_LEAST_ONCE    });
                mqttClient2.ConnectionClosed += OnClientdisconnected;
                mqttClient2.Connect("HakkebuCollector", "BadUte", "Skrimskrom");

            }).ContinueWith(t =>
            {
                if (t.IsFaulted)
                {
                    
                    t.Dispose(); // throw away task and wait for reconnection

                }
            }, TaskContinuationOptions.OnlyOnFaulted);
            Thread.Sleep(5000);
        }
        private void OnClientdisconnected(object sender, EventArgs e)
        {
            Console.WriteLine("disconn");
            Thread.Sleep(10000);
            StartMQTTcomm();
            // throw new NotImplementedException();
        }
        static bool IsServiceRunning(string serviceName)
        {
            try
            {
                using (ServiceController sc = new ServiceController(serviceName))
                {
                    return sc.Status == ServiceControllerStatus.Running;
                }
            }
            catch (InvalidOperationException)
            {
                // Service does not exist
                return false;
            }
        }

        void InsertToSql(string sqlquery, string connectionString = null)
        {
            using (SqlConnection connection = new SqlConnection(connectionString ?? ConnectionString))
            {

                SqlCommand command = new SqlCommand(); //inserteqdat, connection
                command.CommandText = sqlquery;
                command.Connection = connection;
                connection.Open();
                try
                {
                    int aff = command.ExecuteNonQuery();

                }
                catch
                {
                    //write to eventlog
                    //MessageBox.Show("Error encountered during INSERT operation.");
                }
                finally
                {
                    connection.Close();
                }
                //connection.Close();
            }
        }

        private void MqttClient_MqttMsgPublishReceived(object sender, uPLibrary.Networking.M2Mqtt.Messages.MqttMsgPublishEventArgs e)
        {


           
           // EventLog.WriteEntry("Ny_Hakkebuchecker", "Parsing content from string");
            string message = Encoding.UTF8.GetString(e.Message);
            List<string> messagelist = message.Split(',').ToList();
            string souretime = messagelist[0];
            string status = messagelist[1];
            if (status == "0") PrepearSendMailHakkebu("", status);
            LastMessage = DateTime.Now;
          //  EventLog.WriteEntry("Ny_Hakkebuchecker", "String raw" + message);

            string inserteqdat = "INSERT INTO [dbo].[HakkebuStatus] ([Servertime] ,[InsertTime]  ,[Type]) VALUES ('"+souretime+ "' ,CURRENT_TIMESTAMP   ,"+status+")";
            InsertToSql(inserteqdat);

            string deleteold = "delete  FROM [HakkebuHeartBeat].[dbo].[HakkebuStatus]  where Servertime < current_timestamp - 30 ";
            InsertToSql(deleteold);
            //sn            Battery level  temperature       distance        


        }
        private void PrepearSendMailHakkebu(string lastreport, string status)
        {
            string bodystring="";
                if(lastreport=="") lastreport= LastMessage.ToString("yyyy-MM-dd HH:mm:ss");
                if(status=="0") bodystring = "The Windows server at Hakkebu has just booted. Last report time was:" + lastreport;
                else bodystring = "The Windows server has not reported. Last report time was:" + lastreport;
            SendMail(bodystring, "Hakkebu");
                /*
            MailMessage mailMessage = new MailMessage();
        mailMessage.From = new MailAddress("post@nysny.no");
        mailMessage.To.Add("petterarne@gmail.com");
                        mailMessage.Subject = "Varsle Hakkebu";
                        mailMessage.Body = bodystring;

                        SmtpClient smtpClient = new SmtpClient();
        smtpClient.Host = "smtp.titan.email";
                        smtpClient.EnableSsl = true;
                        //  smtpClient.Port = 465;
                        smtpClient.UseDefaultCredentials = true;
                        smtpClient.Credentials = new NetworkCredential("post@nysny.no", "Kakemoms0");
        smtpClient.EnableSsl = true;

                        try
                        {
                            smtpClient.Send(mailMessage);
                            Console.WriteLine("Email Sent Successfully.");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Error: " + ex.Message);
                        }*/
        }

        private void SendMail(string bodystring, string subjectstring)
        {
           

            MailMessage mailMessage = new MailMessage();
            mailMessage.From = new MailAddress("post@nysny.no");
            mailMessage.To.Add("petterarne@gmail.com");
            mailMessage.Subject = subjectstring;
            mailMessage.Body = bodystring;

            SmtpClient smtpClient = new SmtpClient();
            smtpClient.Host = "smtp.titan.email";
            smtpClient.EnableSsl = true;
            //  smtpClient.Port = 465;
            smtpClient.UseDefaultCredentials = true;
            smtpClient.Credentials = new NetworkCredential("post@nysny.no", "Kakemoms0");
            smtpClient.EnableSsl = true;

            try
            {
                smtpClient.Send(mailMessage);
                Console.WriteLine("Email Sent Successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
            }
        }





        public void GetSensors()
        {
            string queryGetsensorsString = "SELECT   sensors.locationid, sensors.location, sensors.Active,  MAX(data_1.time) AS lasttime FROM     sensors INNER JOIN data AS data_1 ON sensors.locationid = data_1.locationid GROUP BY sensors.locationid, sensors.location, sensors.Active ";



            using (SqlConnection connection = new SqlConnection(ConnectionStringSnow))
            {
                SqlCommand command = new SqlCommand(queryGetsensorsString, connection);
                //command.Parameters.AddWithValue("@tPatSName", "Your-Parm-Value");
                connection.Open();
                SqlDataReader reader = command.ExecuteReader();
                try
                {

                    while (reader.Read())
                    {
                        // string b1 = reader["BattId1"]?.ToString()??"0";
                        //string b2 = reader["BattId2"]?.ToString() ?? "0";

                        int ord = reader.GetOrdinal("locationid");
                        int id = 0;
                        if (!reader.IsDBNull(ord)) id = reader.GetInt16(ord);
                        //  if (Int32.TryParse(reader["locationid"].ToString(), out id)) ;
                        DateTime lastread=DateTime.Now;
                       
                        ord = reader.GetOrdinal("lasttime");
                        lastread = reader.GetDateTime(ord);


                        bool active = false;
                        int activeint = 0;
                        ord = reader.GetOrdinal("Active");
                        if (!reader.IsDBNull(ord)) activeint = reader.GetInt16(ord);
                        if (activeint == 1) active = true;
                        else active = false;      
                        Sensors.Add(new Sensor(id, reader["location"]?.ToString() ?? "", lastread, active));
                        
                    }
                }
                finally
                {
                    // Always call Close when done reading.
                    reader.Close();
                }
                connection.Close();
            }
        
        }

        DateTime LastMessage { get;set; }=DateTime.Now;
        private MqttClient mqttClient2 { get; set; }
        //internal string ConnectionString = "Server=NYSNYSVR1\\SQLEXPRESS;Database=HakkebuHeartBeat;User Id=Hakkebu;Password=skrimskrom;Encrypt=False";
        private string MQTTHost { get; set; } = "192.168.4.34";

        internal string ConnectionString { get; set; }
        internal string ConnectionStringSnow { get; set; }
        public List<Sensor> Sensors { get; set; }
    }
}
