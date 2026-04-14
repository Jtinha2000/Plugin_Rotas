using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlimpPlugin.Models.SubModels
{
    public class FarmData
    {
        public DateTime StartTime { get; set; }
        public uint XpEarned { get; set; }
        public uint ItemsAmount { get; set; }
        public FarmData()
        {
            ItemsAmount = 0;
            XpEarned = 0;
            StartTime = DateTime.Now;
        }
    }
}
