using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace MuscleFarmer
{
    // Original code by Hector Gonzalez.
    // When no shirt is equipped, the game draws a white undershirt from
    // the shirts spritesheet. This mod makes that sheet transparent only
    // while the player is shirtless, so the muscular torso shows; as soon
    // as a shirt is equipped the normal sheet is restored and the shirt
    // is visible again.
    public class ModEntry : Mod
    {
        private IRawTextureData transparentShirts;
        private bool wasShirtless;

        public override void Entry(IModHelper helper)
        {
            this.transparentShirts = helper.ModContent.Load<IRawTextureData>("assets/transparent_shirts.png");
            helper.Events.Content.AssetRequested += this.OnAssetRequested;
            helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
            helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        }

        private bool IsShirtless()
        {
            return Context.IsWorldReady && Game1.player.shirtItem.Value == null;
        }

        private void OnAssetRequested(object sender, AssetRequestedEventArgs e)
        {
            if (!e.NameWithoutLocale.IsEquivalentTo("Characters/Farmer/shirts"))
                return;
            if (!this.IsShirtless())
                return;

            e.Edit(asset =>
            {
                var editor = asset.AsImage();
                editor.PatchImage(
                    this.transparentShirts,
                    targetArea: new Rectangle(0, 0, this.transparentShirts.Width, this.transparentShirts.Height),
                    patchMode: PatchMode.Replace
                );
            });
        }

        private void OnSaveLoaded(object sender, SaveLoadedEventArgs e)
        {
            this.wasShirtless = this.IsShirtless();
            this.Helper.GameContent.InvalidateCache("Characters/Farmer/shirts");
        }

        private void OnUpdateTicked(object sender, UpdateTickedEventArgs e)
        {
            if (!Context.IsWorldReady)
                return;

            bool shirtless = this.IsShirtless();
            if (shirtless != this.wasShirtless)
            {
                this.wasShirtless = shirtless;
                this.Helper.GameContent.InvalidateCache("Characters/Farmer/shirts");
                this.Monitor.Log(shirtless ? "Shirtless: bare torso." : "Shirt equipped: normal shirt.", LogLevel.Debug);
            }
        }
    }
}
