using BlimpPlugin.Models.Enums;
using BlimpPlugin.Models.SubModels;
using Rocket.Unturned.Chat;
using SDG.Unturned;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BlimpPlugin.Models
{
    public class RouteSession
    {
        public static List<EReason> AdviseReasons = new List<EReason> { EReason.ExitedVehicle, EReason.VehicleDestroyed, EReason.UnloadedPlugin, EReason.RouteDeleted, EReason.ChangedSeat };

        public Player Deliverer { get; set; }
        public FarmData Data { get; set; }
        public RouteModel AttendedRoute { get; set; }
        public List<AliveBlimp> Blimps { get; set; }
        public bool Constructed { get; set; } = false;
        public RouteSession()
        {
        }
        public RouteSession(Player deliverer, RouteModel attendedRoute)
        {
            Data = new FarmData();
            Blimps = new List<AliveBlimp>();
            Deliverer = deliverer;
            Main.Instance.StartCoroutine(Instantiate());
            AttendedRoute = attendedRoute;
        }

        public IEnumerator Instantiate()
        {
            yield return new WaitUntil(() => Constructed);
            if (!CheckSafe())
                EndSession(EReason.None);
            else
            {
                foreach (SVector3 BlimPos in AttendedRoute.Blimps)
                    Blimps.Add(new AliveBlimp(BlimPos.ReturnToOriginal(), this, false));
            }

            if (Blimps.Count <= 2)
            {
                EndSession(EReason.None);
                yield break;
            }

            if (AttendedRoute.RandomOrder)
                Blimps.RandomOrDefault().StartBlimp();
            else
                Blimps[0].StartBlimp();
        }
        public void NextBlimp(bool GiveItem)
        {
            AliveBlimp CurrentBlimp = Blimps.FirstOrDefault(X => X.IsActive);
            if (CurrentBlimp == null)
            {
                EndSession(EReason.None);
                return;
            }
            int CurrentBlimpIndex = Blimps.IndexOf(CurrentBlimp);
            CurrentBlimp.ResolveBlimp(false);
            if (GiveItem)
                GiveItems();

            AliveBlimp NewActiveBlimp = null;
            if (AttendedRoute.RandomOrder)
            {
                List<AliveBlimp> DisponibleBlips = new List<AliveBlimp>(Blimps);
                DisponibleBlips.Remove(CurrentBlimp);
                NewActiveBlimp = DisponibleBlips.RandomOrDefault();
            }
            else
                NewActiveBlimp = Blimps[CurrentBlimpIndex == (Blimps.Count - 1) ? 0 : CurrentBlimpIndex + 1];
            NewActiveBlimp.StartBlimp();
        }
        public void GiveItems()
        {
            if (!CheckSafe())
            {
                EndSession(EReason.None);
                return;
            }

            InteractableVehicle Vehicle = Deliverer.movement.getVehicle();
            Dictionary<ushort, int> Items = AttendedRoute.FarmType.GetDrops(Vehicle.asset.id);
            ItemCurrencyAsset Currency = Assets.find(new Guid(Main.Instance.Configuration.Instance.ItemCurrency)) as ItemCurrencyAsset;
            while (Items.Count > 0)
            {
                KeyValuePair<ushort, int> ItemData = Items.First();
                Item GiveItem = new Item(Assets.find(EAssetType.ITEM, ItemData.Key) as ItemAsset, EItemOrigin.WORLD);
                for (int Amount = ItemData.Value; Amount > 0; Amount--)
                {
                    if (!Main.Instance.Configuration.Instance.PrioritizeTrunk || !Vehicle.trunkItems.tryAddItem(GiveItem))
                    {
                        if (!Deliverer.inventory.tryAddItem(GiveItem, false))
                        {
                            if (Main.Instance.Configuration.Instance.PrioritizeTrunk || !Vehicle.trunkItems.tryAddItem(GiveItem))
                            {
                                ItemManager.dropItem(GiveItem, Vehicle.transform.position, true, true, true);
                            }
                        }
                    }         
                }

                uint ItemValue = 0;
                if (Currency != null && Currency.entries.Any(X => X.item.Find().id == ItemData.Key))
                    ItemValue = Currency.entries.First(X => X.item.Find().id == ItemData.Key).value;
                Data.ItemsAmount += (uint)ItemData.Value;
                Data.XpEarned += (uint)ItemData.Value * ItemValue;

                Items.Remove(ItemData.Key);
            }
        }
        public bool CheckSafe() =>
            Deliverer.movement.getVehicle() != null && AttendedRoute != null && AttendedRoute.IsAvaliable && AttendedRoute.FarmType.ValidVehicle(Deliverer.movement.getVehicle().asset.id);
        public void EndSession(EReason Cause)
        {
            Main.Instance.Routes.Remove(this);
            while (Blimps.Count > 0)
                Blimps[0].ResolveBlimp(true);
            if (AdviseReasons.Contains(Cause))
                ChatManager.serverSendMessage(Main.Instance.Translate("EndedSession", (DateTime.Now - Data.StartTime).ToString(@"hh\:mm\:ss"), Data.ItemsAmount, Data.XpEarned, Cause.ToString()), Color.white, null, Deliverer.channel.owner, EChatMode.SAY, null, true);
        }
    }
}
