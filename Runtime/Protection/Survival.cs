using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Klepto
{
    internal static class Survival
    {
        private static bool ready;
        private static Assembly dependency;
        public static bool NoDeath { get; private set; }
        public static bool NoDamage { get; private set; }
        public static bool InfStamina { get; private set; }

        public static void RefillStamina()
        {
            if (!InfStamina) return;
            var controller = PlayerController.instance;
            if (controller && controller.EnergyStart > 0 && controller.EnergyCurrent < controller.EnergyStart)
                controller.EnergyCurrent = controller.EnergyStart;
        }

        public static string Toggle(Ability ability)
        {
            if (ability == Ability.InfStamina)
            {
                InfStamina = !InfStamina;
                RefillStamina();
                return InfStamina ? "Inf Stamina ON" : "Inf Stamina OFF";
            }
            try
            {
                if (!ready)
                {
                    LoadLibrary();
                    Install();
                    ready = true;
                }
                if (ability == Ability.NoDamage)
                {
                    NoDamage = !NoDamage;
                    if (NoDamage) return "No Damage ON";
                    return NoDeath ? "No Damage OFF, No Death ON" : "No Damage OFF";
                }
                NoDeath = !NoDeath;
                if (NoDamage) return NoDeath ? "No Death ON, No Damage active" : "No Death OFF, No Damage active";
                return NoDeath ? "No Death ON, map hazards still kill" : "No Death OFF";
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                return "Protection unavailable. See Player.log";
            }
        }

        private static void LoadLibrary()
        {
            if (dependency != null) return;
            foreach (var library in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (library.GetName().Name != "0Harmony") continue;
                dependency = library;
                return;
            }
            using (var source = typeof(Survival).Assembly.GetManifestResourceStream("harmony"))
            using (var stream = new MemoryStream())
            {
                if (source == null) throw new InvalidDataException("Missing Harmony dependency");
                source.CopyTo(stream);
                dependency = Assembly.Load(stream.ToArray());
            }
            AppDomain.CurrentDomain.AssemblyResolve += ResolveLibrary;
        }

        private static Assembly ResolveLibrary(object sender, ResolveEventArgs args)
        {
            return new AssemblyName(args.Name).Name == "0Harmony" ? dependency : null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Install()
        {
            DamageHooks.Install();
        }

        public static void Disable()
        {
            NoDeath = NoDamage = InfStamina = false;
        }
    }
}
