using System.Linq;
using NUnit.Framework;
using Tunisia.Core;
using Tunisia.UI;
using Tunisia.World.Lighting;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Tunisia.Tests.EditMode
{
    public class UiTests
    {
        [Test]
        public void PromptsSplitTheirKeyIntoAKeycap()
        {
            Assert.AreEqual(("E", "hail the taxi"), GameHud.SplitKey("E: hail the taxi"));
            Assert.AreEqual(("E", "héler le taxi"), GameHud.SplitKey("E : héler le taxi"));
            Assert.AreEqual(("1/2", "menu"), GameHud.SplitKey("1/2: menu"));
            Assert.AreEqual(((string)null, "Ekbes E bech tebda el khedma"), GameHud.SplitKey("Ekbes E bech tebda el khedma"));
            Assert.AreEqual(((string)null, ""), GameHud.SplitKey(null));
        }

        [Test]
        public void EveryPromptKeyIsTheInteractKey()
        {
            // The prompts all say "E"; the Interact action must really be on E (it used to be G).
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            Assert.IsNotNull(asset);
            var interact = asset.FindActionMap("Player").FindAction("Interact");
            Assert.That(interact.bindings.Any(b => b.path == "<Keyboard>/e"), "Interact is not on E");
            var turbo = asset.FindActionMap("Player").FindAction("Turbo");
            Assert.That(turbo.bindings.All(b => b.path != "<Keyboard>/e"), "E is also Turbo");
        }

        [Test]
        public void MenuTextIsTranslated()
        {
            foreach (var key in Loc.Keys.Where(k => k.StartsWith("menu.") || k.StartsWith("ctl.") || k == "phone.menu"))
                foreach (Language lang in System.Enum.GetValues(typeof(Language)))
                    Assert.IsFalse(string.IsNullOrWhiteSpace(Loc.Get(key, lang)), key + " " + lang);
        }

        [Test]
        public void ThemeUsesTheInterFont()
        {
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/AhlaPanelSettings.asset");
            Assert.IsNotNull(ps);
            Assert.AreEqual("AhlaRuntimeTheme", ps.themeStyleSheet.name);
            StringAssert.Contains("Ahla.uss", System.IO.File.ReadAllText("Assets/UI/AhlaRuntimeTheme.tss"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<FontAsset>("Assets/UI/Fonts/Inter-Regular SDF.asset"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<FontAsset>("Assets/UI/Fonts/Inter-SemiBold SDF.asset"));
            Assert.IsTrue(System.IO.File.Exists("Assets/UI/Fonts/Inter-OFL.txt"), "keep the font licence next to it");
        }

        [Test]
        public void CanopyCeilingFindsTheLowestLeavesOverhead()
        {
            CanopyCeiling.Clear();
            try
            {
                CanopyCeiling.Add(new Vector3(10f, 0f, 10f), 2.4f, 2.9f);
                CanopyCeiling.Add(new Vector3(12f, 0f, 10f), 2.1f, 2.9f);
                Assert.AreEqual(2.1f, CanopyCeiling.Below(new Vector3(11f, 3f, 10f)), 1e-4f);
                Assert.AreEqual(2.4f, CanopyCeiling.Below(new Vector3(7.5f, 3f, 10f)), 1e-4f);
                Assert.IsTrue(float.IsPositiveInfinity(CanopyCeiling.Below(new Vector3(30f, 3f, 10f))));
                // Canopies near a cell edge are found from the neighbouring cell too.
                CanopyCeiling.Add(new Vector3(15.9f, 0f, 0f), 2f, 2.9f);
                Assert.AreEqual(2f, CanopyCeiling.Below(new Vector3(17.5f, 3f, 0f)), 1e-4f);
            }
            finally { CanopyCeiling.Clear(); }
        }

        [Test]
        public void TheCityBuildRecordsItsTreeCanopies()
        {
            var set = AssetDatabase.LoadAssetAtPath<TreeCanopySet>("Assets/Generated/City/TunisCity_Canopies.asset");
            Assert.IsNotNull(set, "Rebuild the city: Tunisia > City > Build Tunis Centre-Ville");
            Assert.Greater(set.canopies.Count, 100);
            foreach (var c in set.canopies.Take(50))
            {
                Assert.That(c.y, Is.InRange(0.8f, 4f), "canopy underside");
                Assert.That(c.w, Is.InRange(1.5f, 4f), "canopy radius");
            }
        }
    }
}
