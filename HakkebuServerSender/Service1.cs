using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HakkebuServerSender
{
    public partial class Service1 : ServiceBase
    {
        public Service1()
        {
            InitializeComponent();
        }

        public void onDebug()
        {

            OnStart(null);
        }

        protected override void OnStart(string[] args)
        {
            Thread.Sleep(3000); // delay before connecting to mqtt
            Wc = new WorkerCode();

        }

        protected override void OnStop()
        {
        }
        public static WorkerCode Wc { get; set; }
    }
}
