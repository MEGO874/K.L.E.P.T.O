using System;
using System.Linq;
using Mono.Cecil;

namespace Klepto
{
    internal sealed class ApiCheck
    {
        private readonly BuildReport report;

        public ApiCheck(BuildReport report)
        {
            this.report = report;
        }

        public void Inspect(string directory)
        {
            using (var libraries = new ManagedLibraries(directory, report))
            using (var runtime = libraries.Read(BundledFiles.Read("runtime")))
            {
                var module = runtime.MainModule;
                foreach (var reference in module.AssemblyReferences.Where(IsGameDependency))
                {
                    try
                    {
                        var library = libraries.Resolve(reference);
                        CheckReferences(module, reference.Name);
                        if (reference.Name == GameFiles.AssemblyName) CheckReflectedFields(library.MainModule);
                    }
                    catch (Exception error)
                    {
                        report.Problems.Add(reference.Name + ".dll: cannot read required metadata (" + error.GetType().Name + ").");
                    }
                }
            }
        }

        private static bool IsGameDependency(AssemblyNameReference reference)
        {
            return reference.Name == GameFiles.AssemblyName || reference.Name == "PhotonUnityNetworking" ||
                reference.Name.StartsWith("Unity", StringComparison.Ordinal);
        }

        private void CheckReferences(ModuleDefinition runtime, string library)
        {
            foreach (var type in runtime.GetTypeReferences().Where(t => t.Scope.Name == library))
            {
                var actual = type.Resolve();
                bool visible = actual != null && (actual.IsPublic || actual.IsNestedPublic);
                report.Check(library + ": " + type.FullName, visible, actual == null ? null : "non-public type");
            }

            foreach (var member in runtime.GetMemberReferences().Where(m => m.DeclaringType.Scope.Name == library))
            {
                var method = member as MethodReference;
                if (method != null) CheckMethod(method);
                var field = member as FieldReference;
                if (field != null) CheckField(field);
            }
        }

        private void CheckMethod(MethodReference reference)
        {
            var owner = reference.DeclaringType.Resolve();
            var method = owner == null ? null : owner.Methods.FirstOrDefault(m => m.FullName == reference.FullName);
            if (method == null && (reference.DeclaringType is GenericInstanceType ||
                reference.DeclaringType.Scope.Name != GameFiles.AssemblyName))
                method = reference.Resolve();
            bool matches = method != null && method.IsPublic && method.HasThis == reference.HasThis;
            if (matches)
            {
                report.Verified.Add(reference.FullName);
                return;
            }
            string alternatives = owner == null ? null : string.Join(" or ", owner.Methods
                .Where(m => m.Name == reference.Name).Take(3).Select(m => m.Attributes + " " + m.FullName));
            report.Check(reference.FullName, false, alternatives);
        }

        private void CheckField(FieldReference reference)
        {
            var owner = reference.DeclaringType.Resolve();
            var field = owner == null ? null : owner.Fields.FirstOrDefault(f => f.Name == reference.Name);
            bool matches = field != null && field.IsPublic && field.FullName == reference.FullName;
            if (matches && reference.DeclaringType.Scope.Name == GameFiles.AssemblyName)
            {
                bool singleton = reference.Name == "instance" || reference.Name == "Instance";
                matches = field.IsStatic == singleton;
            }
            report.Check(reference.FullName, matches, field == null ? null : field.Attributes + " " + field.FullName);
        }

        private void CheckReflectedFields(ModuleDefinition game)
        {
            Require(game, "Enemy", "Health", "EnemyHealth");
            Require(game, "EnemyHealth", "healthCurrent", "System.Int32");
            Require(game, "EnemyHealth", "dead", "System.Boolean");
            Require(game, "ExtractionPoint", "isShop", "System.Boolean");
            Require(game, "ExtractionPoint", "currentState", "ExtractionPoint/State");
            Require(game, "GameDirector", "DisableInputTimer", "System.Single");
            Require(game, "GameDirector", "disableEscMenuTimer", "System.Single");
            Require(game, "LocalizedAsset", "stringReference", "UnityEngine.Localization.LocalizedString");
            Require(game, "PlayerAvatar", "playerName", "System.String");
            Require(game, "PlayerAvatar", "isLocal", "System.Boolean");
            Require(game, "PlayerAvatar", "isDisabled", "System.Boolean");
            Require(game, "PlayerAvatar", "deadSet", "System.Boolean");
            Require(game, "PlayerDeathHead", "triggered", "System.Boolean");
            Require(game, "PlayerHealth", "health", "System.Int32");
            Require(game, "PlayerHealth", "maxHealth", "System.Int32");
            Require(game, "ValuableObject", "dollarValueCurrent", "System.Single");
            Require(game, "ValuableObject", "dollarValueOverride", "System.Int32");
            Require(game, "SemiAffectExploding", "semiAffect", "SemiAffect");
            Require(game, "SemiAffect", "playerAvatar", "PlayerAvatar");
            RequireMethod(game, "SemiAffectExploding", "TargetResolve");
            RequireMethod(game, "HurtCollider", "PlayerHurt", "PlayerAvatar");
            RequireMethod(game, "PlayerHealth", "Hurt", "System.Int32", "System.Boolean", "System.Int32", "System.Boolean");

            var state = game.GetType("ExtractionPoint/State");
            foreach (string label in new[] { "Active", "Warning", "Extracting", "Success", "Surplus", "TaxReturn", "Complete" })
                report.Check("ExtractionPoint/State::" + label,
                    state != null && state.IsEnum && state.Fields.Any(field => field.Name == label && field.IsLiteral));
        }

        private void RequireMethod(ModuleDefinition game, string owner, string name, params string[] arguments)
        {
            var type = game.GetType(owner);
            bool found = type != null && type.Methods.Any(method => method.Name == name && !method.IsStatic &&
                method.ReturnType.FullName == "System.Void" &&
                method.Parameters.Select(parameter => parameter.ParameterType.FullName).SequenceEqual(arguments));
            report.Check(owner + "::" + name + "(" + string.Join(",", arguments) + ")", found);
        }

        private void Require(ModuleDefinition game, string owner, string name, string type)
        {
            var declaringType = game.GetType(owner);
            var field = declaringType == null ? null : declaringType.Fields.FirstOrDefault(f => f.Name == name);
            bool matches = field != null && !field.IsStatic && field.FieldType.FullName == type;
            report.Check(type + " " + owner + "::" + name, matches, field == null ? null : field.Attributes + " " + field.FullName);
        }
    }
}
