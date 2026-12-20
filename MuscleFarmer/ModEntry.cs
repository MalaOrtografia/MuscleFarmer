using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace MuscleFarmer
{
    // Original code by Hector Gonzalez.
    // When no shirt is equipped, the game draws a white undershirt.
    // This mod tracks the equipped shirt and invalidates the shirt
    // texture so Content Patcher can swap in the bare-torso look
    // only while shirtless, leaving normal shirts untouched.
    public class ModEntry : Mod
    {
        private bool wasShirtless;

        public override void Entry(IModHelper helper)
        {
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        }

        private void OnUpdateTicked(object sender, UpdateTickedEventArgs e)
        {
            if (!Context.IsWorldReady)
                return;

            bool shirtless = Game1.player.shirtItem.Value == null;
            if (shirtless != wasShirtless)
            {
                wasShirtless = shirtless;
                Helper.GameContent.InvalidateCache("Characters/Farmer/shirts");
                Helper.GameContent.InvalidateCache("Characters/Farmer/farmer_base");
                Monitor.Log(shirtless ? "Shirtless: bare torso." : "Shirt equipped: normal shirt.", LogLevel.Debug);
            }
        }
    }
}
