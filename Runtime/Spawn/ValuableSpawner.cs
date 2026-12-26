using System;
using System.Reflection;
using Photon.Pun;
using UnityEngine;

namespace Klepto
{
    internal sealed class ValuableSpawner
    {
        private const float Delay = 0.55f;
        private static readonly FieldInfo BagValue = typeof(ValuableObject).GetField("dollarValueOverride",
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private float nextSpawn;

        public static string BlockReason(LevelCatalog catalog)
        {
            if (!catalog.IsCurrent()) return "Available on a generated level";
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return "Only the host can spawn";
            var player = PlayerAvatar.instance;
            if (!player || !player.playerHealth || !player.playerTransform ||
                GameFields.Flag(player, "deadSet") || GameFields.Flag(player, "isDisabled"))
                return "Waiting for local player";
            return null;
        }

        public string Spawn(LevelCatalog catalog, bool money, float now)
        {
            string blocked = BlockReason(catalog);
            if (blocked != null) return blocked;
            if (now < nextSpawn) return "Wait before spawning again";
            var selected = catalog.Items.Selected;
            if (!money && selected == null) return "Select a valuable first";
            int price = money ? catalog.Items.Price : 0;
            var reference = money ? null : catalog.SelectedPrefab();
            if (money && (BagValue == null || BagValue.FieldType != typeof(int))) return "Money bag unavailable";
            if (!money && (reference == null || !reference.IsValid())) return "Item unavailable on this level";

            var prefab = money ? MoneyBag(price) : reference.Prefab;
            if (!prefab || !prefab.GetComponent<ValuableObject>()) return "Missing valuable prefab";
            Vector3 position;
            if (!TryPosition(money ? "Small" : selected.Size, out position)) return "Face a clear patch of floor";
            string path = money ? "Valuables/" + prefab.name : reference.ResourcePath;
            if (!catalog.IsCurrent() || !SemiFunc.IsMasterClientOrSingleplayer()) return "Level or host changed";
            nextSpawn = now + Delay;
            var result = SemiFunc.IsMultiplayer()
                ? PhotonNetwork.InstantiateRoomObject(path, position, Quaternion.identity, 0, null)
                : UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity);
            if (!result) return "Could not spawn this item";
            var value = result.GetComponent<ValuableObject>();
            if (!value) return "Missing value component";
            if (money) BagValue.SetValue(value, price);
            value.DollarValueSetLogic();
            return money ? "Spawned money bag $" + price : "Spawned " + selected.Name;
        }

        private static GameObject MoneyBag(int price)
        {
            var assets = AssetManager.instance;
            if (!assets) return null;
            if (price >= 10000) return assets.surplusValuableBig;
            return price >= 5000 ? assets.surplusValuableMedium : assets.surplusValuableSmall;
        }

        private static bool TryPosition(string size, out Vector3 position)
        {
            position = Vector3.zero;
            Camera camera = GameDirector.instance.MainCamera;
            if (!camera) camera = Camera.main;
            if (!camera) return false;
            Vector3 origin = camera.transform.position;
            var forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.5f) return false;
            float radius = size == "Tiny" || size == "Small" ? 0.25f : size == "Medium" ? 0.42f : 0.75f;
            float distance = 1.2f + radius;
            const int layers = Physics.DefaultRaycastLayers;
            const QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore;
            if (Physics.Raycast(origin, forward, distance, layers, triggers)) return false;
            RaycastHit hit;
            if (!Physics.Raycast(origin + forward * distance, Vector3.down, out hit, 3.5f, layers, triggers)) return false;
            if (hit.normal.y < 0.55f || (hit.point - PlayerAvatar.instance.playerTransform.position).sqrMagnitude > 16f)
                return false;
            position = hit.point + Vector3.up * (radius + 0.13f);
            if (Physics.Linecast(origin, position, layers, triggers)) return false;
            return !Physics.CheckSphere(position, radius, layers, triggers);
        }
    }
}
