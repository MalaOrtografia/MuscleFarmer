using System;
using System.Reflection;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace MuscleFarmer
{
    public class ModEntry : Mod
    {
        private IRawTextureData transparentShirts;
        private IRawTextureData torso;
        private bool wasShirtless;
        private string lastShirtId = "?";

        public override void Entry(IModHelper helper)
        {
            this.transparentShirts = helper.ModContent.Load<IRawTextureData>("assets/transparent_shirts.png");
            this.torso = helper.ModContent.Load<IRawTextureData>("assets/torso.png");
            helper.Events.Content.AssetRequested += this.OnAssetRequested;
            helper.Events.GameLoop.SaveLoaded += (s, e) => { this.wasShirtless = this.IsShirtless(); this.Helper.GameContent.InvalidateCache("Characters/Farmer/farmer_base"); this.Helper.GameContent.InvalidateCache("Characters/Farmer/shirts"); };
            helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        }

        private object GetShirtItem()
        {
            Type game1 = Type.GetType("StardewValley.Game1, Stardew Valley");
            object player = game1.GetProperty("player", BindingFlags.Public | BindingFlags.Static).GetValue(null);
            object shirtRef = player.GetType().GetField("shirtItem").GetValue(player);
            return shirtRef.GetType().GetProperty("Value").GetValue(shirtRef);
        }

        private bool IsShirtless()
        {
            if (!Context.IsWorldReady) return false;
            object shirt = this.GetShirtItem();
            string id = shirt == null ? "null" : shirt.GetType().GetProperty("ItemId")?.GetValue(shirt)?.ToString();
            if (id != this.lastShirtId)
            {
                this.lastShirtId = id;
                this.Monitor.Log($"MuscleFarmer shirtItem ItemId={id}", LogLevel.Info);
            }
            return shirt == null || id == "129" || id == "130";
        }

        private void OnAssetRequested(object sender, AssetRequestedEventArgs e)
        {
            bool isBase = e.NameWithoutLocale.IsEquivalentTo("Characters/Farmer/farmer_base");
            bool isShirts = e.NameWithoutLocale.IsEquivalentTo("Characters/Farmer/shirts");
            if (!isBase && !isShirts) return;
            if (!this.IsShirtless()) return;
            var image = isBase ? this.torso : this.transparentShirts;
            e.Edit(asset =>
            {
                var editor = asset.AsImage();
                Type rectType = Type.GetType("Microsoft.Xna.Framework.Rectangle, MonoGame.Framework");
                int w = isBase ? image.Width : 256;
                int h = isBase ? image.Height : 320;
                object rect = Activator.CreateInstance(rectType, 0, 0, w, h);
                editor.GetType().GetMethod("PatchImage", new[] { typeof(IRawTextureData), rectType, rectType, typeof(PatchMode) })
                    .Invoke(editor, new object[] { image, null, rect, isBase ? PatchMode.Overlay : PatchMode.Replace });
            });
        }

        private void OnUpdateTicked(object sender, UpdateTickedEventArgs e)
        {
            if (!Context.IsWorldReady) return;
            string before = this.lastShirtId;
            bool shirtless = this.IsShirtless();
            if (shirtless != this.wasShirtless || before != this.lastShirtId)
            {
                this.wasShirtless = shirtless;
                this.Helper.GameContent.InvalidateCache("Characters/Farmer/farmer_base"); this.Helper.GameContent.InvalidateCache("Characters/Farmer/shirts");
            }
        }
    }
}
