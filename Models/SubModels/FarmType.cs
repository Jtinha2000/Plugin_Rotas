using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace BlimpPlugin.Models.SubModels
{
    public class FarmType
    {
        public string Name { get; set; }
        [XmlArrayItem("VehicleID")]
        public List<ushort> Vehicles { get; set; }
        [XmlArrayItem("VehicleID")]
        public List<ushort> SpecialVehicles { get; set; }
        public List<FarmItem> Drops { get; set; }
        public int DropsAmount { get; set; }
        public int SpecialDropsAmount { get; set; }
        public FarmType()
        {
            
        }
        public FarmType(string name, List<ushort> vehicles, List<ushort> specialVehicles, List<FarmItem> drops, int dropsAmount, int specialDropsAmount)
        {
            Name = name;
            Vehicles = vehicles;
            SpecialVehicles = specialVehicles;
            Drops = drops;
            DropsAmount = dropsAmount;
            SpecialDropsAmount = specialDropsAmount;
        }
        public static FarmType GenerateRandomNew() 
        {
            FarmType RandomType = new FarmType();
            Random Randomizer = new Random();
            RandomType.Name = $"RandomFarm #" + Randomizer.Next(1, 99).ToString("D2");
            RandomType.SpecialDropsAmount = Randomizer.Next(3, 5);
            RandomType.DropsAmount = Randomizer.Next(1, 2);
            RandomType.Drops = new List<FarmItem>();
            for(int Amount = Randomizer.Next(2, 5); Amount > 0; Amount--)
                RandomType.Drops.Add(FarmItem.GenerateRandomNew());
            RandomType.Vehicles = new List<ushort>();
            for (int Amount = Randomizer.Next(1, 3); Amount > 0; Amount--)
                RandomType.Vehicles.Add((ushort)Randomizer.Next(1, ushort.MaxValue));
            RandomType.SpecialVehicles = new List<ushort>();
            for (int Amount = Randomizer.Next(1, 3); Amount > 0; Amount--)
                RandomType.SpecialVehicles.Add((ushort)Randomizer.Next(1, ushort.MaxValue));
            return RandomType;
        }

        public bool ValidVehicle(ushort VehicleID) =>
            SpecialVehicles.Contains(VehicleID) || Vehicles.Contains(VehicleID);
        public bool SpecialVehicle(ushort VehicleID) => 
            SpecialVehicles.Contains(VehicleID);
        public Dictionary<ushort, int> GetDrops(ushort VehicleID)
        {
            Dictionary<ushort, int> IDAmount = new Dictionary<ushort, int>();
            if (!ValidVehicle(VehicleID))
                return IDAmount;

            Random Randomizer = new Random();
            bool IsSpecial = SpecialVehicle(VehicleID);
            foreach (FarmItem Drop in Drops.OrderBy(X => X.DropChance))
            {
                if (IDAmount.Count >= (IsSpecial ? SpecialDropsAmount : DropsAmount))
                    break;
                if (Randomizer.Next(0, 100) > (IsSpecial ? Drop.SpecialDropChance : Drop.DropChance))
                    continue;

                int Amount = Randomizer.Next(Drop.MinAmount, Drop.MaxAmount);
                if (IDAmount.ContainsKey(Drop.ItemID))
                    IDAmount[Drop.ItemID] += Amount;
                else
                    IDAmount.Add(Drop.ItemID, Amount);
            }
            return IDAmount;
        }
    }
}
