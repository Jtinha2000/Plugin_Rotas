using BlimpPlugin.Models.SubModels;
using Rocket.API;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlimpPlugin
{
    public class Configuration : IRocketPluginConfiguration
    {
        public List<FarmType> FarmTypes { get; set; }

        public float EffectLifetime { get; set; }
        public float ColliderRadius { get; set; }
        public ushort BlimpEffectID { get; set; }
        public string ItemCurrency { get; set; }
        public bool PrioritizeTrunk { get; set; }
        public void LoadDefaults()
        {
            EffectLifetime = 50;
            ColliderRadius = 5;
            BlimpEffectID = 120;
            ItemCurrency = "ba0fc4d756b54da09f80b2c1ab255636";
            PrioritizeTrunk = true;
            FarmTypes = new List<FarmType>
            {
                new FarmType("Fazenda", new List<ushort>{ 85}, new List<ushort>{ 0}, new List<FarmItem>(){ new FarmItem(15, 1, 2, 100, 100), new FarmItem( 13, 1, 1, 10, 10) }, 2, 2),
            };
        }
    }
}
