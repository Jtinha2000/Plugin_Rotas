using Rocket.API;
using Rocket.Unturned.Chat;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlimpPlugin.Commands.PlayerCommands
{
    public class StartCommand : IRocketCommand
    {
        public AllowedCaller AllowedCaller => AllowedCaller.Player;

        public string Name => "StartSession";

        public string Help => "";

        public string Syntax => "/StartSession <LookingIntoVehicle>";

        public List<string> Aliases => new List<string> { "SessionStart", "JobStart", "StartJob", "FarmStart", "StartFarm", "Farm" };

        public List<string> Permissions => new List<string> { "FarmPermission" };

        public void Execute(IRocketPlayer caller, string[] command)
        {
            Player Caller = PlayerTool.getPlayer(new Steamworks.CSteamID(ulong.Parse(caller.Id)));
            if (Caller == null)
                return;

            InteractableVehicle Vehicle = Caller.movement.getVehicle();
            if (Vehicle == null)
                Main.Instance.PlayerEquipment_OnPlayerPunched(Caller.equipment, EPlayerPunch.LEFT);
            else
            {
                if (!Vehicle.isDriven || Vehicle.passengers[0].player.player != Caller)
                    return;

                Main.Instance.TryStartFarm(Caller, Vehicle, true);
            }
        }
    }
}
