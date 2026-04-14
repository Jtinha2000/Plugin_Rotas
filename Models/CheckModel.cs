using BlimpPlugin.Models.SubModels;
using SDG.Unturned;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BlimpPlugin.Models
{
    public class CheckModel
    {
        public static EffectAsset Effect { get; set; }

        public Player Checker { get; set; }
        public RouteModel Target { get; set; }
        public Coroutine CooldownController { get; set; }
        public List<AliveBlimp> Blimps { get; set; }
        public CheckModel(Player player, RouteModel route)
        {
            Checker = player;
            Target = route;
            Blimps = new List<AliveBlimp>();
            Check();
        }

        public void Check()
        {
            foreach (SVector3 BlimPos in Target.Blimps)
                Blimps.Add(new AliveBlimp(BlimPos.ReturnToOriginal(), new RouteSession() { Deliverer = Checker}, true, true));

            CooldownController = Main.Instance.StartCoroutine(CheckRemover());
        }
        public IEnumerator CheckRemover()
        {
            yield return new WaitForSeconds(30);
            Dispose();
        }
        public void Dispose()
        {
            Blimps.ForEach(X => X.ResolveBlimp(false));
            if (CooldownController != null)
                Main.Instance.StopCoroutine(CooldownController);
            Main.Instance.Checks.Remove(this);
        }
    }
}
