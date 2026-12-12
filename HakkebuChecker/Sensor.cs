using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HakkebuChecker
{
    public class Sensor
    {
        public Sensor(int locationid,string locationName,DateTime lastdata,bool active) 
        {
        LocationId = locationid;
            LocationName = locationName;
            LastData = lastdata;
            Active= active;
        }
        public int LocationId { get; set; }
        public string LocationName { get; set; }
        public DateTime LastData { get; set; }
        public bool Active { get; set; }
    
    }
   
}
