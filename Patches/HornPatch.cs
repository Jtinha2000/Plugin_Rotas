using HarmonyLib;
using Rocket.Unturned.Chat;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlimpPlugin.Patches
{
    [HarmonyPatch(typeof(InteractableVehicle), nameof(InteractableVehicle.tellHorn))]
    public static class HornPatch
    {
        [HarmonyPostfix]
        public static void Postfix(InteractableVehicle __instance) 
        {
            Main.Instance.OnHornVehicleRequest(__instance, __instance.passengers[0].player.player);
        }
    }
}
