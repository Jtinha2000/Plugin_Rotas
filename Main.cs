using BlimpPlugin.Models;
using BlimpPlugin.Models.Enums;
using Newtonsoft.Json;
using Rocket.Core.Plugins;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Rocket.Core.Logging;
using System.Threading.Tasks;
using Rocket.Unturned.Events;
using Rocket.Unturned;
using SDG.Unturned;
using Microsoft.Win32;
using Rocket.API.Collections;
using BlimpPlugin.Models.SubModels;
using Rocket.Unturned.Extensions;
using UnityEngine;
using Logger = Rocket.Core.Logging.Logger;
using Rocket.API;
using BlimpPlugin.Commands.PlayerCommands;
using Rocket.Core;
using Rocket.Unturned.Chat;
using HarmonyLib;
using static UnityEngine.GraphicsBuffer;

namespace BlimpPlugin
{
    public class Main : RocketPlugin<Configuration>
    {
        public static Main Instance { get; set; }
        public static Harmony HarmonyInstance { get; set; }
        public List<CheckModel> Checks { get; set; }
        public List<RouteModel> Tracks { get; set; }
        public List<RouteSession> Routes { get; set; }
        public List<RecentPunch> Recents { get; set; }
        protected override void Load()
        {
            Instance = this;
            HarmonyInstance = new Harmony("CommunistDog.BlimpPlugin");
            Checks = new List<CheckModel>();
            Recents = new List<RecentPunch>();
            Routes = new List<RouteSession>();
            if (!File.Exists(Directory + @"\TracksData.json"))
                File.Create(Directory + @"\TracksData.json");
            else
                Tracks = JsonConvert.DeserializeObject<List<RouteModel>>(File.ReadAllText(Directory + @"\TracksData.json"));
            if (Tracks is null)
                Tracks = new List<RouteModel>();
            Tracks.ForEach(X =>
            {
                if (!X.SyncFarmType())
                    Logger.Log($"[{this.Name}] Aviso! {X.Name} não sincronizou seu tipo de farm {X.FarmTypeName}.");
            });

            HarmonyInstance.PatchAll();
            VehicleManager.onSwapSeatRequested += VehicleManager_onSwapSeatRequested;
            PlayerEquipment.OnPunch_Global += PlayerEquipment_OnPlayerPunched;
            VehicleManager.onExitVehicleRequested += VehicleManager_onExitVehicleRequested;
            UnturnedPlayerEvents.OnPlayerDeath += UnturnedPlayerEvents_OnPlayerDeath;
            U.Events.OnPlayerDisconnected += Events_OnPlayerDisconnected;
            VehicleManager.OnPreDestroyVehicle += VehicleManager_OnPreDestroyVehicle;
            if (Level.isLoaded)
                LevelManager_OnLevelLoaded(0);
            else
                Level.onLevelLoaded += LevelManager_OnLevelLoaded;
        }
        protected override void Unload()
        {
            while (Checks.Count > 0)
                Checks.First().Dispose();
            while (Recents.Count > 0)
                Recents.First().Dispose();
            while (Routes.Count > 0)
                Routes[0].EndSession(EReason.UnloadedPlugin);
            using (StreamWriter Writer = new StreamWriter(Directory + @"\TracksData.json", false))
            {
                Writer.Write(JsonConvert.SerializeObject(Tracks));
            }

            HarmonyInstance.UnpatchAll();
            VehicleManager.onSwapSeatRequested -= VehicleManager_onSwapSeatRequested;
            PlayerEquipment.OnPunch_Global -= PlayerEquipment_OnPlayerPunched;
            Level.onLevelLoaded -= LevelManager_OnLevelLoaded;
            VehicleManager.onExitVehicleRequested -= VehicleManager_onExitVehicleRequested;
            UnturnedPlayerEvents.OnPlayerDeath -= UnturnedPlayerEvents_OnPlayerDeath;
            U.Events.OnPlayerDisconnected -= Events_OnPlayerDisconnected;
            VehicleManager.OnPreDestroyVehicle -= VehicleManager_OnPreDestroyVehicle;
        }

        public void VehicleManager_onSwapSeatRequested(Player player, InteractableVehicle vehicle, ref bool shouldAllow, byte fromSeatIndex, ref byte toSeatIndex)
        {
            RouteSession Session = Routes.FirstOrDefault(X => X.Deliverer == player);
            if (Session != null)
                Session.EndSession(EReason.ChangedSeat);
        }
        public void TryStartFarm(Player Player, InteractableVehicle Vehicle, bool NeedInitialCheck)
        {
            if (NeedInitialCheck && (!Configuration.Instance.FarmTypes.Any(X => X.ValidVehicle(Vehicle.asset.id)) || Routes.Any(X => X.Deliverer == Player) || !Vehicle.checkEnter(Player)))
                return;
            List<RouteModel> AvaliableTracks = new List<RouteModel>(Tracks);
            AvaliableTracks.RemoveAll(X => !X.IsAvaliable || !X.FarmType.ValidVehicle(Vehicle.asset.id));

            if (AvaliableTracks.Count == 0)
            {
                ChatManager.serverSendMessage(Translate("NoNextFarm"), Color.white, null, Player.channel.owner, EChatMode.SAY, null, true);
                return;
            }
            AvaliableTracks = AvaliableTracks.OrderBy(X => Vector3.Distance(Player.transform.position, X.GetAvg())).ToList();

            if (!Vehicle.isDriven)
                VehicleManager.ServerForcePassengerIntoVehicle(Player, Vehicle);
            RouteSession Route = new RouteSession(Player, AvaliableTracks[0]);
            Routes.Add(Route);
            Route.Constructed = true;
            ChatManager.serverSendMessage(Translate("StartedSession", AvaliableTracks[0].FarmTypeName), Color.white, null, Player.channel.owner, EChatMode.SAY, null, true);
        }
        public void OnHornVehicleRequest(InteractableVehicle vehicle, Player instigatingPlayer)
        {
            if (!Configuration.Instance.FarmTypes.Any(X => X.ValidVehicle(vehicle.asset.id)) || Routes.Any(X => X.Deliverer == instigatingPlayer))
                return;

            if (Recents.Any(X => X.Puncher == instigatingPlayer && X.VehicleTarget == vehicle))
            {
                TryStartFarm(instigatingPlayer, vehicle, false);
                Recents.FindAll(X => X.Puncher == instigatingPlayer).ForEach(X => X.Dispose());
                return;
            }

            Recents.Add(new RecentPunch(instigatingPlayer, vehicle));
            ChatManager.serverSendMessage(Translate("CheckFarmEnterSiphon"), Color.white, null, instigatingPlayer.channel.owner, EChatMode.SAY, null, true);
        }
        public void PlayerEquipment_OnPlayerPunched(PlayerEquipment Player, EPlayerPunch PunchType)
        {
            if (!Player.player.channel.owner.ToUnturnedPlayer().HasPermissions(new List<string> { "FarmPermission" }))
                return;

            RaycastInfo Hit = DamageTool.raycast(new Ray(Player.player.look.aim.position, Player.player.look.aim.forward), 4f, RayMasks.VEHICLE, Player.player);
            if (Hit.transform == null)
                return;

            InteractableVehicle Vehicle = Hit.vehicle;
            if (Vehicle == null || Vehicle.isDriven || Player.player.movement.getVehicle() != null ||
                !Configuration.Instance.FarmTypes.Any(X => X.ValidVehicle(Vehicle.asset.id)) || Routes.Any(X => X.Deliverer == Player) || !Vehicle.checkEnter(Player.player))
                return;

            if (Recents.Any(X => X.Puncher == Player.player && X.VehicleTarget == Vehicle))
            {
                TryStartFarm(Player.player, Vehicle, false);
                Recents.FindAll(X => X.Puncher == Player.player).ForEach(X => X.Dispose());
                return;
            }

            Recents.Add(new RecentPunch(Player.player, Vehicle));
            ChatManager.serverSendMessage(Translate("CheckFarmEnter"), Color.white, null, Player.channel.owner, EChatMode.SAY, null, true);
        }
        public void LevelManager_OnLevelLoaded(int _)
        {
            AliveBlimp.Effect = Assets.find(EAssetType.EFFECT, Main.Instance.Configuration.Instance.BlimpEffectID) as EffectAsset;
            CheckModel.Effect = Assets.find(EAssetType.EFFECT, 120) as EffectAsset;
        }
        public void VehicleManager_onExitVehicleRequested(Player Player, InteractableVehicle Behicle, ref bool ShouldAllow, ref UnityEngine.Vector3 pendingLocation, ref float pendingYaw) =>
            CheckAndRemove(Player, EReason.ExitedVehicle);
        public void VehicleManager_OnPreDestroyVehicle(InteractableVehicle Vehicle)
        {
            if (!Vehicle.isDriven)
                return;
            CheckAndRemove(Vehicle.passengers[0].player.player, EReason.VehicleDestroyed);
        }
        public void Events_OnPlayerDisconnected(Rocket.Unturned.Player.UnturnedPlayer Player) =>
            CheckAndRemove(Player.Player, EReason.Disconnected);
        public void UnturnedPlayerEvents_OnPlayerDeath(Rocket.Unturned.Player.UnturnedPlayer Player, SDG.Unturned.EDeathCause cause, SDG.Unturned.ELimb limb, Steamworks.CSteamID murderer) =>
            CheckAndRemove(Player.Player, EReason.PlayerDeath);
        public void CheckAndRemove(Player Player, EReason Cause)
        {
            RouteSession Session = Routes.FirstOrDefault(X => X.Deliverer == Player);
            if (Session != null)
                Session.EndSession(Cause);

            RecentPunch Recent = Recents.FirstOrDefault(X => X.Puncher == Player);
            if (Recent != null)
                Recent.Dispose();

            CheckModel Check = Checks.FirstOrDefault(X => X.Checker == Player);
            if (Check != null)
                Check.Dispose();
        }

        public override TranslationList DefaultTranslations => new TranslationList
        {
            { "CheckFarmEnterSiphon", "<color=#A9D19D>[Farm</color><color=#E1E38D> System]</color> Para inciar a sessão de farm, buzine novamente." },
            { "ListedSpecific", "<color=#A9D19D>[Farm</color><color=#E1E38D> System]</color> A rota <color=#D9D9D9>'{0}'</color>, do tipo <color=#D9D9D9>{1}</color>" +
                ", possuí <color=#D9D9D9>{3}</color> blimps registrados (IsRandomOrdered: {2})." }, //Target.Name, Target.FarmTypeName, Target.RandomOrder, Target.Blimps.Count()
            { "ListedNotFinded", "<color=#A9D19D>[Farm</color><color=#E1E38D> System]</color> A rota <color=#D9D9D9>'{0}'</color> não foi encontrada, de toda" +
                " a forma, segue a lista das rotas disponíveis: <color=#D9D9D9>{1}</color>"},
            { "Listed", "<color=#A9D19D>[Farm</color><color=#E1E38D> System]</color> Lista das rotas disponíveis: \n<color=#D9D9D9>{0}</color>\n\nPara detalhes" +
                " use <color=#A9D19D>/Route List</color><color=#E1E38D> <Track Name></color>" },
            { "Checked", "<color=#A9D19D>[Farm</color><color=#E1E38D> System]</color> Todos os blimps da rota '{0}' estão soltando efeitos agora." },
            { "InvalidName", "<color=#B05656>[Farm</color><color=#B05656> System]</color> O nome <color=#D9D9D9>'{0}'</color> é inválido! Retire os espaços ou tente outro que não esteja sendo usado." },
            { "FarmInvalid", "<color=#B05656>[Farm</color><color=#B05656> System]</color> O <b>tipo</b> <color=#D9D9D9>'{0}'</color> não foi encontrado na configuração.\nTipos disponíveis: <color=#E1E38D>{1}</color>\"" },
            { "RandomInvalid", "<color=#B05656>[Farm</color><color=#B05656> System]</color> O valor <color=#D9D9D9>'{0}'</color> não equivale a um booleano. Tente para verdadeiro: <color=#97C797>'true'</color> ou para falso: <color=#C79797>'false'</color>." },
            { "Created", "<color=#A9D19D>[Farm</color><color=#E1E38D> System]</color> A rota <color=#D9D9D9>'{0}'</color> (<color=#D9D9D9>{1}</color>) foi criada com sucesso (IsRandomOrdered: {2})!" },
            { "Removed", "<color=#A9D19D>[Farm</color><color=#E1E38D> System]</color> A rota <color=#D9D9D9>{0}</color> foi removida com sucesso!" },
            { "NotFinded", "<color=#B05656>[Farm</color><color=#B05656> System]</color> Nenhuma rota com o nome <color=#D9D9D9>'{0}'</color> foi encontrada. Disponíveis: <color=#E1E38D>{1}</color>" },
            { "Setted", "<color=#A9D19D>[Farm</color><color=#E1E38D> System]</color> O ponto de blimp foi adicionado com sucesso à rota <color=#D9D9D9>{0}</color>!" },
            { "WrongUsage", "<color=#B05656>[Farm</color><color=#B05656> System]</color> Uso errôneo do comando! <color=#E1E38D>{0}</color>." },
            { "CheckFarmEnter", "<color=#A9D19D>[Farm</color><color=#E1E38D> System]</color> Para inciar a sessão de farm, bata novamente." },
            { "NoBlimps", "<color=#B05656>[Farm</color><color=#B05656> System]</color> A rota <color=#D9D9D9>'{0}'</color> não possuí blimps para serem checkados!" },
            { "NoBlimps2", "<color=#B05656>[Farm</color><color=#B05656> System]</color> A rota <color=#D9D9D9>'{0}'</color> não possuí blimps para serem removidos!" },
            { "CantWithRoute", "<color=#B05656>[Farm</color><color=#B05656> System]</color> Você não pode manipular uma rota enquanto está rodando!" },
            { "CantWithRoute2", "<color=#B05656>[Farm</color><color=#B05656> System]</color> Você não pode manipular a rota <color=#E1E38D>'{0}'</color> enquanto houverem" +
                " sessões em aberto!" },
            { "NoNextFarm", "<color=#A9D19D>[Farm</color><color=#E1E38D> System]</color> Impossível inicializar a sessão de farm, avise aos administradores!" },
            { "EndedSession", "<color=#A9D19D>[Farm</color><color=#E1E38D> System]</color> Sua sessão foi interrompida! (Duração: <color=#E1E38D>{0}</color>) (Items: <color=#A9D19D>{1}x</color>) (Valor: <color=#E1E38D>{2} XP</color>) (Causa: <color=#A9D19D>{3}</color>)" },
            { "StartedSession", "<color=#A9D19D>[Farm</color><color=#E1E38D> System]</color> Sessão de farm de <color=#E1E38D>'{0}'</color> foi iniciada com sucesso! (Abra seu mapa)" },
            { "Unsetted", "<color=#A9D19D>[Farm</color><color=#E1E38D> System]</color> A rota <color=#E1E38D>'{0}'</color> teve <color=#E1E38D>{2}</color> blimps, no raio de <color=#E1E38D>{1}</color>m, excluídos." }, //Target.Name, Distance, BlimpsToRemove.Count
            { "InvalidDistance", "<color=#B05656>[Farm</color><color=#B05656> System]</color> O parâmetro de distância <color=#E1E38D>'{0}'</color> está inválido, deve ser um valor númerico sem letras, verifique a formatação." },
        };
    }
}
