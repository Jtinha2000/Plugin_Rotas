using BlimpPlugin.Models;
using BlimpPlugin.Models.SubModels;
using Rocket.API;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using static SDG.Unturned.WeatherAsset;
using static UnityEngine.GraphicsBuffer;

namespace BlimpPlugin.Commands.Editor
{
    public class RouteCommand : IRocketCommand
    {
        public static List<string> FalseAliases = new List<string>() { "false", "nao", "não" };
        public static List<string> TrueAliases = new List<string>() { "true", "sim", "real" };

        public AllowedCaller AllowedCaller => AllowedCaller.Player;

        public string Name => "Route";

        public string Help => "";

        public string Syntax => "/Route <b><Add/Rem/List/Check/Set/Unset></b>";

        public List<string> Aliases => new List<string> { "Track", "Tracks", "Blimp", "Blimps", "Routes" };

        public List<string> Permissions => new List<string> { "RouteManagerPermission" };

        public void Execute(IRocketPlayer caller, string[] command)
        {
            Player Caller = PlayerTool.getPlayer(new Steamworks.CSteamID(ulong.Parse(caller.Id)));
            CheckModel Check = Main.Instance.Checks.FirstOrDefault(X => X.Checker == Caller);
            if (Caller == null)
                return;
            if (Main.Instance.Routes.Any(X => X.Deliverer == Caller))
            {
                ChatManager.serverSendMessage(Main.Instance.Translate("CantWithRoute"), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                return;
            }

            if (command.Length < 1)
            {
                ChatManager.serverSendMessage(Main.Instance.Translate("WrongUsage", Syntax), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                return;
            }

            if (command[0].ToLower() == "add")
            {
                if (command.Length < 2)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("WrongUsage", "/Route Add <b><TrackName></b>"), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }
                string Name = command[1];
                if (!RouteModel.CheckNameValid(Name))
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("InvalidName", Name), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }

                if (command.Length < 3)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("WrongUsage", "/Route Add <TrackName> <b><FarmType></b>"), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }
                string FarmTypeString = command[2];
                FarmType Type = Main.Instance.Configuration.Instance.FarmTypes.FirstOrDefault(X => NameTool.checkNames(FarmTypeString, X.Name));
                if (Type == null)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("FarmInvalid", FarmTypeString, GetTypesNames()), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }

                if (command.Length < 4)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("WrongUsage", "/Route Add <TrackName> <FarmType> <b><IsRandom></b>"), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }
                string RandomString = command[3];
                if (!FalseAliases.Concat(TrueAliases).Any(X => X == RandomString.ToLower()))
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("RandomInvalid", RandomString), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }
                bool Random = TrueAliases.Contains(RandomString.ToLower());

                Main.Instance.Tracks.Add(new RouteModel(Type, Name, Random, new List<SVector3>()));
                ChatManager.serverSendMessage(Main.Instance.Translate("Created", Name, Type.Name, (Random ? "<color=#97C797>True</color>" : "<color=#B20E0E>False</color>")), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
            }
            else if (command[0].ToLower() == "rem" || command[0].ToLower() == "remove")
            {
                if (command.Length < 2)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("WrongUsage", "/Route Rem <b><TrackName></b>"), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }

                RouteModel Target = Main.Instance.Tracks.FirstOrDefault(X => NameTool.checkNames(command[1].ToLower(), X.Name.ToLower()));
                if (Target == null)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("NotFinded", command[1], GetRoutesNames()), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }

                Target.RemoveRoute(true);
                ChatManager.serverSendMessage(Main.Instance.Translate("Removed", Target.Name), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
            }
            else if (command[0].ToLower() == "check")
            {
                if (Check != null)
                    Check.Dispose();

                if (command.Length < 2)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("WrongUsage", "/Route Check <b><TrackName></b>"), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }

                RouteModel Target = Main.Instance.Tracks.FirstOrDefault(X => NameTool.checkNames(command[1].ToLower(), X.Name.ToLower()));
                if (Target == null)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("NotFinded", command[1], GetRoutesNames()), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }

                if (Target.Blimps.Count == 0)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("NoBlimps", Target.Name), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }

                Main.Instance.Checks.Add(new CheckModel(Caller, Target));
                if (!Caller.teleportToLocation(Target.GetAvg(), Caller.look.yaw))
                    foreach (SVector3 Blimp in Target.Blimps)
                        if (Caller.teleportToLocation(Target.GetAvg(), Caller.look.yaw))
                            break;
                ChatManager.serverSendMessage(Main.Instance.Translate("Checked", Target.Name), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
            }
            else if (command[0].ToLower() == "list")
            {
                if (command.Length < 2)
                    ChatManager.serverSendMessage(Main.Instance.Translate("Listed", GetRoutesNames()), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                else
                {
                    RouteModel Target = Main.Instance.Tracks.FirstOrDefault(X => NameTool.checkNames(command[1].ToLower(), X.Name.ToLower()));
                    if (Target == null)
                    {
                        ChatManager.serverSendMessage(Main.Instance.Translate("ListedNotFinded", command[1], GetRoutesNames()), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                        return;
                    }

                    ChatManager.serverSendMessage(Main.Instance.Translate("ListedSpecific", Target.Name, Target.FarmTypeName, (Target.RandomOrder ? "<color=#97C797>True</color>" : "<color=#B20E0E>False</color>"), Target.Blimps.Count()), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                }
            }
            else if (command[0].ToLower() == "set")
            {
                if (command.Length < 2)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("WrongUsage", "/Route Set <b><TrackName></b>"), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }

                RouteModel Target = Main.Instance.Tracks.FirstOrDefault(X => NameTool.checkNames(command[1].ToLower(), X.Name.ToLower()));
                if (Target == null)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("NotFinded", command[1], GetRoutesNames()), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }
                if (Main.Instance.Routes.Any(X => X.AttendedRoute == Target))
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("CantWithRoute2", Target.Name), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }
                Target.Blimps.Add(SVector3.GetSerializable(Caller.transform.position));
                if (Check != null)
                    Check.Dispose();
                Main.Instance.Checks.Add(new CheckModel(Caller, Target));
                ChatManager.serverSendMessage(Main.Instance.Translate("Setted", Target.Name), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
            }
            else if (command[0].ToLower() == "unset")
            {
                if (command.Length < 2)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("WrongUsage", "/Route Unset <b><TrackName></b>"), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }

                RouteModel Target = Main.Instance.Tracks.FirstOrDefault(X => NameTool.checkNames(command[1].ToLower(), X.Name.ToLower()));
                if (Target == null)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("NotFinded", command[1], GetRoutesNames()), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }
                if (Main.Instance.Routes.Any(X => X.AttendedRoute == Target))
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("CantWithRoute2", Target.Name), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }
                if (Target.Blimps.Count == 0)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("NoBlimps2", Target.Name), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }
                if (command.Length < 3)
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("WrongUsage", "/Route Unset <TrackName> <b><Distance></b>"), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }
                if (!float.TryParse(command[2].ToLower().Replace(".", ","), out float Distance))
                {
                    ChatManager.serverSendMessage(Main.Instance.Translate("InvalidDistance", command[2]), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                    return;
                }

                ChatManager.serverSendMessage(Main.Instance.Translate("Unsetted", Target.Name, Distance, Target.Blimps.RemoveAll(X => Vector3.Distance(Caller.transform.position, X.ReturnToOriginal()) <= Distance)), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
            }
            else
            {
                ChatManager.serverSendMessage(Main.Instance.Translate("WrongUsage", Syntax), Color.white, null, Caller.channel.owner, EChatMode.SAY, null, true);
                return;
            }
        }
        public string GetTypesNames()
        {
            string Types = "Nenhum";
            if (Main.Instance.Configuration.Instance.FarmTypes.Count > 0)
            {
                Types = "";
                foreach (FarmType Type in Main.Instance.Configuration.Instance.FarmTypes)
                    Types += "'" + Type.Name + "', ";
                Types = Types.Remove(Types.Length - 2);
                Types += ".";
            }
            return Types;
        }
        public string GetRoutesNames()
        {
            string Routes = "Nenhuma";
            if (Main.Instance.Tracks.Count > 0)
            {
                Routes = "";
                foreach (RouteModel Model in Main.Instance.Tracks)
                    Routes += "'" + Model.Name + "', ";
                Routes = Routes.Remove(Routes.Length - 2);
                Routes += ".";
            }
            return Routes;
        }
    }
}
