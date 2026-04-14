using BlimpPlugin.Models.SubModels;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BlimpPlugin.Models
{
    public class RouteModel
    {
        [JsonIgnore]
        public FarmType FarmType { get; set; }
        [JsonIgnore]
        public bool IsAvaliable => FarmType != null && Blimps.Count > 2;

        public string Name { get; set; }
        public string FarmTypeName { get; set; }
        public bool RandomOrder { get; set; }
        public List<SVector3> Blimps { get; set; }
        public RouteModel()
        {
            
        }
        public RouteModel(FarmType farmType, string name, bool randomOrder, List<SVector3> blimps)
        {
            FarmType = farmType;
            Name = name;
            FarmTypeName = farmType.Name;
            RandomOrder = randomOrder;
            Blimps = blimps;
        }
        public RouteModel(string name, string farmTypeName, bool randomOrder, List<SVector3> blimps)
        {
            Name = name;
            FarmTypeName = farmTypeName;
            RandomOrder = randomOrder;
            Blimps = blimps;

            SyncFarmType();
        }

        public Vector3 GetAvg()
        {
            float X = 0;
            float Y = 0;
            float Z = 0;

            foreach(SVector3 Blimp in Blimps)
            {
                X += Blimp.X;
                Y += Blimp.Y;
                Z += Blimp.Z;
            }

            X /= Blimps.Count;
            Y /= Blimps.Count;
            Z /= Blimps.Count;

            return new Vector3(X, Y, Z);
        }
        public void RemoveRoute(bool Permanent = false)
        {
            if (Permanent)
                Main.Instance.Tracks.Remove(this);

            List<RouteSession> Sessions = Main.Instance.Routes.FindAll(X => X.AttendedRoute == this);
            foreach(RouteSession Session in Sessions)
                Session.EndSession(Enums.EReason.RouteDeleted);
            List<CheckModel> Checks = Main.Instance.Checks.FindAll(X => X.Target == this);
            foreach (CheckModel Check in Checks)
                Check.Dispose();
        }
        public bool SyncFarmType()
        {
            FarmType Farm = Main.Instance.Configuration.Instance.FarmTypes.FirstOrDefault(X => X.Name.ToLower() == FarmTypeName.ToLower());
            if (Farm == null)
                return false;

            FarmType = Farm;
            return true;
        }
        public static bool CheckNameValid(string NewName) =>
            !NewName.Contains(" ") && !Main.Instance.Tracks.Any(X => X.Name.ToLower() == NewName.ToLower());
    }
}
