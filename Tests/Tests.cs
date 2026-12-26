using System;
using System.IO;
using System.Windows.Forms;

namespace Klepto
{
    internal static class Tests
    {
        private static int checks;

        public static void Equal<T>(T expected, T actual, string name)
        {
            if (!object.Equals(expected, actual))
                throw new InvalidOperationException(name + ": expected " + expected + ", got " + actual);
            checks++;
        }

        [STAThread]
        private static int Main(string[] args)
        {
            string output = Path.GetFullPath(args[1]);
            string temporary = Path.Combine(output, "test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temporary);
            Files.Home = Path.Combine(temporary, Product.Name);
            try
            {
                BundledFiles.RegisterMetadataReader();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                TestSettings();
                TestLabels();
                TestLayers();
                StatusTests.Run();
                MenuTests.Run(output);
                SpawnTests.Run(output);
                SessionTests.Run(args[0], temporary, output);
                Console.WriteLine("Passed " + checks + " checks.");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
            finally
            {
                if (Path.GetDirectoryName(temporary) == output &&
                    Path.GetFileName(temporary).StartsWith("test-", StringComparison.Ordinal))
                    Directory.Delete(temporary, true);
            }
        }

        private static void TestSettings()
        {
            const string profile = "1,0,1,60,0,2,63,59,63,37,0,3,2,3";
            var settings = new Settings();
            Equal(true, Profile.Decode(profile, settings), "legacy profile");
            Equal(profile, Profile.Encode(settings), "profile round trip");
            Equal(false, Profile.Decode("broken", settings), "invalid profile");
            Equal(profile, Profile.Encode(settings), "invalid profile leaves settings unchanged");

            settings.Selection = MenuRow.LastOption;
            settings.MinimumPrice = 10000;
            settings.Adjust(1);
            Equal(11000, settings.MinimumPrice, "upper price step");
            settings.Adjust(-1);
            settings.Adjust(-1);
            Equal(9500, settings.MinimumPrice, "lower price step");
            settings.SelectTab(-1);
            Equal(Category.Extraction, settings.Tab, "wrap tabs");
            settings.MoveSelection(-1);
            Equal(MenuRow.Thickness, settings.Selection, "wrap rows");
            Profile.Save(settings);
            var copy = new Settings();
            Equal(true, Profile.Reload(copy), "reload profile");
            Equal(Profile.Encode(settings), Profile.Encode(copy), "saved values");
        }

        private static void TestLabels()
        {
            var settings = new Settings();
            var monster = new Label(TargetKind.Monster, "Gnome") { Health = 20, MaxHealth = 20 };
            Equal("GNOME 20/20 [58m]", monster.Format(settings, 58), "monster");
            var loot = new Label(TargetKind.Valuable, "Vase") { Price = 4600 };
            Equal("VASE $4600 [25m]", loot.Format(settings, 25), "valuable");
            settings.SelectTab((int)Category.Valuables);
            settings.Selection = MenuRow.SecondOption;
            settings.Adjust(1);
            Equal("$4600 [25m]", loot.Format(settings, 25), "hidden name");
            Equal("SKIN [7m]", new Label(TargetKind.SkinBox, "").Format(settings, 7), "skin box");
            Equal("SOS VEGA [12m]", new Label(TargetKind.Head, "Vega").Format(settings, 12), "revive head");
            Equal("TRUCK [15m]", new Label(TargetKind.Truck, "").Format(settings, 15), "truck");
            var station = new Label(TargetKind.Extraction, "");
            station.Station = Label.StationFrom("Extracting");
            Equal("EXTRACTION ON [40m]", station.Format(settings, 40), "active station");
            station.Station = Label.StationFrom("Idle");
            Equal("EXTRACTION OFF [40m]", station.Format(settings, 40), "idle station");
            station.Station = Label.StationFrom("Complete");
            Equal("COMPLETE [40m]", station.Format(settings, 40), "complete station");
            Equal(false, Glyphs.Contains("桜"), "fallback for other scripts");
        }

        private static void TestLayers()
        {
            var layers = new LayerAssignment();
            Equal(0, layers.Assign(900, 500, 1000, 600), "first target");
            Equal(1, layers.Assign(920, 510, 990, 550), "second target");
            Equal(2, layers.Assign(930, 520, 985, 545), "third target");
            Equal(0, layers.Assign(20, 30, 40, 50), "disjoint target");
            layers.Clear();
            Equal(0, layers.Assign(920, 510, 990, 550), "new frame");
        }
    }
}
