using SDG.Unturned;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BlimpPlugin.Models.SubModels
{
    public class RecentPunch
    {
        public Player Puncher { get; set; }
        public InteractableVehicle VehicleTarget { get; set; }
        public Coroutine Controller { get; set; }
        public RecentPunch()
        {

        }
        public RecentPunch(Player puncher, InteractableVehicle vehicleTarget)
        {
            Puncher = puncher;
            VehicleTarget = vehicleTarget;
            Controller = Main.Instance.StartCoroutine(Remover());
        }
        public void Dispose()
        {
            if (Controller != null)
                Main.Instance.StopCoroutine(Controller);
            Main.Instance.Recents.Remove(this);
        }
        public IEnumerator Remover()
        {
            yield return new WaitForSeconds(5);
            Dispose();
        }
    }
}
