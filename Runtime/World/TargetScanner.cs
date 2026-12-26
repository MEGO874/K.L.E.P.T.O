using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Klepto
{
    internal sealed class TargetScanner
    {
        public readonly List<Target> Targets = new List<Target>();
        public readonly List<MeshPart> Parts = new List<MeshPart>();
        private readonly EnglishNames names = new EnglishNames();

        public void Scan()
        {
            Targets.Clear();
            Parts.Clear();
            ScanMonsters();
            ScanValuables();
            ScanPlayers();
            ScanExtraction();
        }

        private static T[] All<T>() where T : Component
        {
            return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
        }

        private Target Track(Component root, TargetKind kind, string name, Transform anchor = null, GameObject model = null)
        {
            var target = new Target(root, kind, name, anchor);
            Targets.Add(target);
            if (target.Group != Category.Extraction)
                MeshPart.Collect(Parts, target, model ? model : root.gameObject);
            return target;
        }

        public static bool IsSpawned(EnemyParent monster)
        {
            return monster && (!monster.EnableObject || monster.EnableObject.activeInHierarchy);
        }

        private void ScanMonsters()
        {
            foreach (var monster in All<EnemyParent>())
            {
                if (!IsSpawned(monster)) continue;
                var enemy = monster.GetComponentInChildren<Enemy>();
                var target = Track(monster, TargetKind.Monster, names.Monster(monster), enemy ? enemy.CenterTransform : null);
                target.MonsterHealth = monster.GetComponentInChildren<EnemyHealth>();
                if (!target.MonsterHealth && enemy)
                    target.MonsterHealth = GameFields.Read<EnemyHealth>(enemy, "Health", null);
            }
        }

        private void ScanValuables()
        {
            foreach (var item in All<ValuableObject>())
            {
                if (!item || item.GetComponent<CosmeticWorldObject>()) continue;
                Track(item, TargetKind.Valuable, DisplayName.Clean(item.name, "Valuable"));
            }

            foreach (var box in All<CosmeticWorldObject>())
                if (box) Track(box, TargetKind.SkinBox, "Skin box");
        }

        private static bool IsLocal(PlayerAvatar avatar)
        {
            return !avatar || avatar == PlayerAvatar.instance || GameFields.Flag(avatar, "isLocal");
        }

        public static bool IsAlive(Component avatar)
        {
            return !GameFields.Flag(avatar, "isDisabled") && !GameFields.Flag(avatar, "deadSet");
        }

        private void ScanPlayers()
        {
            foreach (var player in All<PlayerAvatar>())
            {
                if (IsLocal(player) || !IsAlive(player)) continue;
                GameObject model = player.playerAvatarVisuals ? player.playerAvatarVisuals.gameObject : null;
                var target = Track(player, TargetKind.Player, EnglishNames.Player(player), player.playerTransform, model);
                target.PlayerHealth = player.playerHealth;
            }

            foreach (var head in All<PlayerDeathHead>())
            {
                if (!head || IsLocal(head.playerAvatar) || !GameFields.Flag(head, "triggered")) continue;
                Track(head, TargetKind.Head, EnglishNames.Player(head.playerAvatar), null, head.meshParent);
            }
        }

        private void ScanExtraction()
        {
            foreach (var point in All<ExtractionPoint>())
            {
                if (!point || GameFields.Flag(point, "isShop")) continue;
                Track(point, TargetKind.Extraction, "Extraction", point.extractionArea ? point.extractionArea.transform : null);
            }

            if (TruckSafetySpawnPoint.instance)
            {
                Track(TruckSafetySpawnPoint.instance, TargetKind.Truck, "Truck");
                return;
            }
            var doors = All<TruckDoor>();
            if (doors.Length > 0) Track(doors[0], TargetKind.Truck, "Truck");
        }
    }
}
