using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Klepto
{
    internal static class DamageHooks
    {
        private const string Owner = "klepto.local.survival";
        [ThreadStatic] private static HurtCollider source;

        public static void Install()
        {
            var hit = AccessTools.DeclaredMethod(typeof(HurtCollider), "PlayerHurt", new[] { typeof(PlayerAvatar) });
            var damage = AccessTools.DeclaredMethod(typeof(PlayerHealth), "Hurt",
                new[] { typeof(int), typeof(bool), typeof(int), typeof(bool) });
            var explosion = AccessTools.DeclaredMethod(typeof(SemiAffectExploding), "TargetResolve", Type.EmptyTypes);
            if (hit == null || damage == null || explosion == null)
                throw new MissingMethodException("Incompatible damage methods");
            var harmony = new Harmony(Owner);
            try
            {
                harmony.Patch(hit, prefix: Handler("EnterHit"), finalizer: Handler("LeaveHit"));
                harmony.Patch(damage, prefix: Handler("LimitDamage"));
                harmony.Patch(explosion, prefix: Handler("AllowExplosionDeath"));
            }
            catch
            {
                harmony.Unpatch(hit, HarmonyPatchType.All, Owner);
                harmony.Unpatch(damage, HarmonyPatchType.All, Owner);
                harmony.Unpatch(explosion, HarmonyPatchType.All, Owner);
                throw;
            }
        }

        private static HarmonyMethod Handler(string name)
        {
            return new HarmonyMethod(typeof(DamageHooks).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));
        }

        private static void EnterHit(HurtCollider __instance, out HurtCollider __state)
        {
            __state = source;
            source = __instance;
        }

        private static void LeaveHit(HurtCollider __state)
        {
            source = __state;
        }

        private static bool AllowExplosionDeath(SemiAffectExploding __instance)
        {
            if (!Survival.NoDeath && !Survival.NoDamage) return true;
            var effect = GameFields.Read<SemiAffect>(__instance, "semiAffect", null);
            var target = GameFields.Read<PlayerAvatar>(effect, "playerAvatar", null);
            return !target || target != PlayerAvatar.instance;
        }

        private static void LimitDamage(PlayerHealth __instance, ref int __0, int __2)
        {
            if ((!Survival.NoDeath && !Survival.NoDamage) || __0 <= 0) return;
            var local = PlayerAvatar.instance;
            if (!local || local.playerHealth != __instance) return;
            if (Survival.NoDamage)
            {
                __0 = 0;
                return;
            }
            int health = GameFields.Read(__instance, "health", 0);
            if (health <= 0 || __0 < health) return;
            if (source && IsMapHazard(source, __2)) return;
            __0 = health - 1;
        }

        private static bool IsMapHazard(HurtCollider hit, int enemyIndex)
        {
            if (hit.deathPit || hit.GetComponentInParent<DeathPitForce>()) return true;
            if (enemyIndex >= 0 || hit.enemyHost || hit.GetComponentInParent<Enemy>() ||
                hit.GetComponentInParent<SlowWalkerAttack>()) return false;
            for (Transform node = hit.transform; node; node = node.parent)
                if (DamageRules.HazardName(node.name)) return true;
            if (hit.GetComponentInParent<RockSlideRock>()) return true;
            if (hit.GetComponentInParent<PhysGrabObject>() || hit.GetComponentInParent<PlayerAvatar>()) return false;
            return hit.GetComponentInParent<Trap>() || hit.GetComponentInParent<global::Module>();
        }
    }
}
