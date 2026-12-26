using System;
using System.IO;
using System.Linq;
using System.Text;

namespace Klepto
{
    internal static class CompatibilityTests
    {
        public static void Run(GameSession session, string fixture, string output)
        {
            string file = Path.Combine(fixture, GameFiles.Scripts);
            byte[] original = File.ReadAllBytes(file);
            BuildReport report = session.Dump();
            Tests.Equal(true, report.Passed, "offline dump passed");
            Tests.Equal(true, report.ScriptCount > 0 && report.StartupCount > 0, "manifest counts");
            Tests.Equal(true, report.Verified.Any(item => item.Contains("EnemyHealth::healthCurrent")), "reflected field");
            Tests.Equal(true, report.Verified.Any(item => item.Contains("GameDirector::SetDisableInput")), "compiled method");
            Tests.Equal(true, report.Verified.Any(item => item.Contains("UnityEngine.")), "Unity dependency");
            Tests.Equal(true, report.Verified.Any(item => item.Contains("::get_Prefab()")), "generic prefab reference");
            Tests.Equal(true, report.Verified.Any(item => item.Contains("PhotonNetwork::InstantiateRoomObject")), "room objects");
            Tests.Equal(true, report.Verified.Any(item => item.Contains("PlayerHealth::Hurt(")), "local damage method");
            Tests.Equal(true, report.Verified.Any(item => item.Contains("SemiAffectExploding::TargetResolve(")), "direct explosion");
            Tests.Equal(true, report.Verified.Any(item => item.Contains("PlayerController::EnergyStart")), "maximum stamina");
            Tests.Equal(true, report.Verified.Any(item => item.Contains("PlayerController::EnergyCurrent")), "current stamina");
            Tests.Equal(true, report.Verified.Any(item => item.Contains("HurtCollider::PlayerHurt(")), "damage source");
            Tests.Equal(true, report.Verified.Any(item => item.Contains("ValuableObject::dollarValueOverride")), "bag value");
            Tests.Equal(true, File.ReadAllBytes(file).SequenceEqual(original), "dump leaves scripts untouched");
            Tests.Equal(false, session.Pending, "dump opens no session");
            Tests.Equal(report.PathOnDisk, session.Dump().PathOnDisk, "stable report per revision");
            Tests.Equal(false, File.ReadAllText(report.PathOnDisk).Contains("Users"), "no Windows path in report");

            TestInvalidJson(session, file, original);
            TestBrokenLibrary(session, fixture, output);
        }

        private static void TestInvalidJson(GameSession session, string file, byte[] original)
        {
            foreach (string text in new[]
            {
                "{", "{}", "{\"names\":[\"Assembly-CSharp.dll\"],\"types\":[16,16]}",
                "{\"names\":[\"Assembly-CSharp.dll\",\"KleptoRuntime.dll\"],\"types\":[16,16]}",
                "{\"names\":[\"Assembly-CSharp.dll\"],\"types\":[2]}",
                "{\"names\":[\"Assembly-CSharp.dll\"],\"names\":[],\"types\":[16]}"
            })
            {
                File.WriteAllText(file, text);
                Tests.Equal("blocked", session.Dump().Result, "bad script registry");
            }
            try
            {
                session.Prepare(report => { throw new InvalidOperationException("Invalid build was offered for launch."); });
                throw new InvalidOperationException("Invalid build was accepted.");
            }
            catch (IOException) { }
            Tests.Equal(false, session.Pending, "rejected build has no journal");
            Tests.Equal(true, File.ReadAllText(Path.Combine(GameSession.Reports, "latest.json")).Contains("blocked"),
                "failure saved automatically");
            File.WriteAllBytes(file, original);
        }

        private static void TestBrokenLibrary(GameSession session, string fixture, string output)
        {
            string library = Path.Combine(fixture, GameFiles.Managed, GameFiles.GameLibrary);
            File.Delete(library);
            var missing = session.Dump();
            Tests.Equal("blocked", missing.Result, "missing library");
            Tests.Equal(true, missing.Problems.Any(issue => issue.Contains(GameFiles.GameLibrary)), "specific missing file");
            File.WriteAllText(library, "Invalid PE", Encoding.ASCII);
            Tests.Equal("blocked", session.Dump().Result, "unreadable library");

            File.Copy(Path.Combine(output, "fixture", GameFiles.GameLibrary), library, true);
            var incompatible = session.Dump();
            Tests.Equal("blocked", incompatible.Result, "incompatible library");
            Tests.Equal(true, incompatible.Problems.Any(issue => issue.Contains("EnemyHealth::healthCurrent") &&
                issue.Contains("System.Single") && issue.Contains("System.Int32")), "changed field type");
            Tests.Equal(true, incompatible.Problems.Any(issue => issue.Contains("SetDisableInput") &&
                issue.Contains("Int32") && issue.Contains("Single")), "changed method signature");
            Tests.Equal(true, incompatible.Problems.Any(issue => issue.Contains("PlayerAvatar")), "missing game type");
            Tests.Equal(false, session.Pending, "incompatible dump leaves session closed");
        }
    }
}
