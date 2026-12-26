using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;

namespace Klepto
{
    [DataContract]
    internal sealed class BuildReport
    {
        private const string ReferenceLibrary = "FD720445EA0F5912062E71C9CABC90CDB17D95576112E48A4758BAA29B5E878A";

        [DataMember(Order = 1)] public readonly int Format = 1;
        [DataMember(Order = 2)] public readonly string Tool = Assembly.GetExecutingAssembly().GetName().Version.ToString();
        [DataMember(Order = 3)] public readonly string ReferenceBuild = Product.GameBuild;
        [DataMember(Order = 4)] public readonly string SteamBuild;
        [DataMember(Order = 5)] public string Result { get; private set; }
        [DataMember(Order = 6)] public readonly List<string> Problems = new List<string>();
        [DataMember(Order = 7)] public readonly List<string> ChangedFiles = new List<string>();
        [DataMember(Order = 8)] public readonly SortedDictionary<string, string> Sha256 =
            new SortedDictionary<string, string>(StringComparer.Ordinal);
        [DataMember(Order = 9)] public int ScriptCount;
        [DataMember(Order = 10)] public int StartupCount;
        [DataMember(Order = 11)] public readonly List<string> Verified = new List<string>();

        public bool Passed { get { return Problems.Count == 0; } }
        public bool IsReference { get { return Result == "reference"; } }
        public string PathOnDisk { get; private set; }

        public BuildReport(string root)
        {
            SteamBuild = GameFiles.SteamBuild(root);
        }

        public void Complete()
        {
            Compare(GameFiles.GameLibrary, ReferenceLibrary);
            Compare("UnityEngine.PhysicsModule.dll", "5F50CA4E6EF3245CE9BD03CCC3825E7B45A298C3F591891B61ABF3916F7A94B4");
            Compare("PhotonUnityNetworking.dll", "4D8EE71430644FC5F2B2FA344EF626880B936AE1BABE24947F91A4780E336205");
            Compare("Unity.InputSystem.dll", "924791EE8C797467E2A5D17A9CA44F410136A65307FD8EF831BD71202261FBA4");
            Compare("Unity.Localization.dll", "FFF012CD077CC8FD1EDFD3C3FBFD0DBD3CAD0A024D2DEFCB840DFDFEEF411A70");
            Compare("UnityEngine.CoreModule.dll", "C839A303A89F5F0F4B8AA7236CFE651F1FA2E51CED2BC483EEEAF5C347423B08");
            Compare("UnityEngine.IMGUIModule.dll", "F22C73819082DA3F68B145384B92BED443A0AC97FF04C88BF07D24DC5050E5B5");
            Compare("UnityEngine.ImageConversionModule.dll", "815E67BD9CB2BC0745D45C03F960D09281372031FC4DC27485DCFFE1E36B9D18");
            Compare("UnityEngine.TextRenderingModule.dll", "F933EDF5C0F9E967D7922C5F3015DEEFA5FC539DBBC970C642BBDBFCA935748F");
            foreach (var manifest in UnityManifest.Required) Compare(manifest.Name, manifest.ReferenceHash);
            bool known = ChangedFiles.Count == 0 && (SteamBuild == null || SteamBuild == ReferenceBuild);
            Result = !Passed ? "blocked" : known ? "reference" : "unverified";
            Verified.Sort(StringComparer.Ordinal);
        }

        private void Compare(string file, string expected)
        {
            string hash;
            if (!Sha256.TryGetValue(file, out hash) || hash != expected) ChangedFiles.Add(file);
        }

        public void Check(string signature, bool found, string actual = null)
        {
            if (found) Verified.Add(signature);
            else Problems.Add("Expected " + signature + (string.IsNullOrEmpty(actual) ? " (missing)" : ", found " + actual));
        }

        public string Summary()
        {
            string header = "Steam build " + (SteamBuild ?? "unknown") + "  |  " + Verified.Count + " checks passed";
            if (!Passed) return header + "\n\n" + string.Join("\n", Problems.Take(4)) +
                (Problems.Count > 4 ? "\nMore details in the report." : "");
            return header + (IsReference ? "\nReference build." : "\nThe required interfaces match. Gameplay is untested.");
        }

        public void Save(string directory)
        {
            var options = new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true };
            var serializer = new DataContractJsonSerializer(typeof(BuildReport), options);
            byte[] data;
            using (var output = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(output, Encoding.UTF8, false, true, "  "))
                    serializer.WriteObject(writer, this);
                data = output.ToArray();
            }
            string name = "compatibility-" + (SteamBuild ?? "unknown") + "-" +
                GameFiles.Fingerprint(data).Substring(0, 12) + ".json";
            PathOnDisk = Path.Combine(directory, name);
            Files.Write(PathOnDisk, data);
            Files.Write(Path.Combine(directory, "latest.json"), data);
        }
    }
}
