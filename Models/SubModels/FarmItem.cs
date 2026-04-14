using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlimpPlugin.Models.SubModels
{
    public class FarmItem
    {
        public ushort ItemID { get; set; }
        public int MinAmount { get; set; }
        public int MaxAmount { get; set; }
        public float DropChance { get; set; }
        public float SpecialDropChance { get; set; }
        public FarmItem()
        {
            
        }
        public FarmItem(ushort itemID, int minAmount, int maxAmount, float dropChance, float specialDropChance)
        {
            ItemID = itemID;
            MinAmount = minAmount;
            MaxAmount = maxAmount;
            DropChance = dropChance;
            SpecialDropChance = specialDropChance;
        }

        public static FarmItem GenerateRandomNew()
        {
            Random Randomizer = new Random();
            FarmItem RandomItem = new FarmItem();
            RandomItem.ItemID = (ushort)Randomizer.Next(5, ushort.MaxValue);
            RandomItem.MinAmount = 1;
            RandomItem.MaxAmount = Randomizer.Next(1, 5);
            RandomItem.DropChance = Randomizer.Next(0, 70);
            RandomItem.SpecialDropChance = Randomizer.Next(70, 100);
            return RandomItem;
        }
    }
}
