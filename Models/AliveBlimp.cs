using Rocket.Unturned.Chat;
using SDG.Unturned;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BlimpPlugin.Models.SubModels
{
    public class AliveBlimp
    {
        class BlimpScript : MonoBehaviour
        {
            internal AliveBlimp BlimpReference { get; set; }
            internal bool Giving { get; set; }
            public void OnTriggerEnter(Collider Other)
            {
                if (!Other.CompareTag("Vehicle") || !BlimpReference.IsActive || Giving)
                    return;

                InteractableVehicle Vehicle = Other.GetComponent<InteractableVehicle>();
                if (Vehicle == null || !Vehicle.checkEnter(BlimpReference.SessionReference.Deliverer) ||
                    !Vehicle.checkDriver(BlimpReference.SessionReference.Deliverer.channel.owner.playerID.steamID) || Giving)
                    return;

                if (!Giving)
                {
                    Giving = true;
                    BlimpReference.SessionReference.NextBlimp(true);
                    Giving = false;
                }
            }
        }
        public static EffectAsset Effect { get; set; }

        public bool IsChecker { get; set; }
        public bool IsActive { get; set; }
        public GameObject Object { get; set; }
        public RouteSession SessionReference { get; set; }
        public Coroutine EffectRenewerController { get; set; }
        public Vector3 Position { get; set; }
        public AliveBlimp()
        {

        }
        public AliveBlimp(Vector3 position, RouteSession Session, bool isChecker, bool Awake = false)
        {
            Position = position;
            SessionReference = Session;
            IsChecker = isChecker;
            if (Awake)
                StartBlimp();
            else
                IsActive = false;
        }

        public void StartBlimp()
        {
            IsActive = true;
            StartEffect();
            if (!IsChecker)
                InstantiateCollider();
            SessionReference.Deliverer.quests.replicateSetMarker(true, Position, "FARM BLIMP");
        }
        public void ResolveBlimp(bool PermanentRemove)
        {
            IsActive = false;
            StopEffect();
            DestroyCollider();
            if (PermanentRemove)
                SessionReference.Blimps.Remove(this);
        }

        public void StartEffect()
        {
            if (Effect == null)
                return;

            EffectRenewerController = Main.Instance.StartCoroutine(EffectRenewer());
        }
        public IEnumerator EffectRenewer()
        {
            TriggerEffectParameters Parameters = new TriggerEffectParameters(IsChecker ? CheckModel.Effect : Effect);
            Parameters.shouldReplicate = true;
            Parameters.SetRelevantPlayer(SessionReference.Deliverer.channel.owner.transportConnection);
            Parameters.position = Position;
            Parameters.wasInstigatedByPlayer = true;
            while (IsActive)
            {
                EffectManager.triggerEffect(Parameters);
                yield return new WaitForSeconds(Main.Instance.Configuration.Instance.EffectLifetime);
            }
        }
        public void StopEffect()
        {
            if (EffectRenewerController != null)
                Main.Instance.StopCoroutine(EffectRenewerController);
            EffectRenewerController = null;
            EffectManager.ClearEffectByGuid((IsChecker ? CheckModel.Effect : Effect).GUID, SessionReference.Deliverer.channel.owner.transportConnection);
        }
        public void InstantiateCollider()
        {
            DestroyCollider();

            Object = new GameObject($"AliveBlimp_ColliderObject_{SessionReference.Deliverer.channel.owner.playerID.characterName}");
            Object.layer = 30;
            Object.transform.position = Position;

            CapsuleCollider Collider = Object.AddComponent<CapsuleCollider>();
            Collider.radius = Main.Instance.Configuration.Instance.ColliderRadius;
            Collider.height = 10f;
            Collider.isTrigger = true;

            BlimpScript Script = Object.AddComponent<BlimpScript>();
            Script.BlimpReference = this;
            Script.Giving = false;
        }
        public void DestroyCollider()
        {
            if (Object != null)
                GameObject.Destroy(Object);
        }
    }
}
