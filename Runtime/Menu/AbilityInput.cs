using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Klepto
{
    internal sealed class AbilityInput
    {
        private readonly AbilityBindings bindings = new AbilityBindings();
        private readonly Key[] keys = new Key[AbilityBindings.All.Length];
        private Ability? capture;

        public bool Listening { get { return capture.HasValue; } }

        public AbilityInput()
        {
            try { bindings.Load(); }
            catch (Exception error) { Debug.LogException(error); }
            foreach (var ability in AbilityBindings.All)
                keys[(int)ability] = (Key)Enum.Parse(typeof(Key), bindings[ability]);
        }

        public void Cancel()
        {
            capture = null;
        }

        public string Click(int x, int y)
        {
            bool bind;
            var choice = AbilityPanel.Hit(x, y, out bind);
            capture = bind ? choice : null;
            if (!choice.HasValue) return null;
            if (bind) return "Press A-Z or F1-F12 except F8. Esc cancels";
            return Survival.Toggle(choice.Value);
        }

        public string Read(Keyboard keyboard)
        {
            if (Listening) return CaptureKey(keyboard);
            string message = null;
            foreach (var ability in AbilityBindings.All)
                if (keyboard[keys[(int)ability]].wasPressedThisFrame)
                    message = Survival.Toggle(ability);
            return message;
        }

        private string CaptureKey(Keyboard keyboard)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Cancel();
                return "Binding cancelled";
            }
            foreach (var control in keyboard.allKeys)
            {
                if (!control.wasPressedThisFrame) continue;
                string key = control.keyCode.ToString();
                if (!AbilityBindings.Allowed(key)) return "Use A-Z or F1-F12 except F8. Esc cancels";
                try
                {
                    if (!bindings.Assign(capture.Value, key)) return "Key already assigned. Esc cancels";
                    keys[(int)capture.Value] = control.keyCode;
                    Cancel();
                    return "Key saved: " + key;
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    Cancel();
                    return "Could not save key. See Player.log";
                }
            }
            return null;
        }

        private static bool Enabled(Ability ability)
        {
            if (ability == Ability.NoDeath) return Survival.NoDeath;
            if (ability == Ability.NoDamage) return Survival.NoDamage;
            return Survival.InfStamina;
        }

        public void Draw(IPanelCanvas canvas)
        {
            AbilityPanel.Draw(canvas, bindings, capture, Enabled);
        }
    }
}
