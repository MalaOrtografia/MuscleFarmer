using System;
using System.Reflection;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace MuscleFarmer
{
    // Original code by Hector Gonzalez.
    // When no shirt is equipped, the game draws a white undershirt.
    // This mod tracks the equipped shirt and invalidates the shirt
    // texture so Content Patcher can swap in the bare-torso look
    // only while shirtless, leaving normal shirts untouched.
    //
    // The player and their equipped shirt are read through reflection
    // so this project only references SMAPI (StardewModdingAPI.dll)
    // and can be compiled in CI without the game DLL.
    public class ModEntry : Mod
    {
        private bool wasShirtless;
        private Type game1Type;

        public override void Entry(IModHelper helper)
        {
            helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        }

        private void OnUpdateTicked(object sender, UpdateTickedEventArgs e)
        {
            if (!Context.IsWorldReady)
                return;

            object player = GetPlayer();
            if (player == null)
                return;

            // Equivalent to: Game1.player.shirtItem.Value == null
            object shirtItem = GetMemberValue(player, "shirtItem");
            object shirt = shirtItem == null ? null : GetMemberValue(shirtItem, "Value");
            bool shirtless = shirt == null;

            if (shirtless != wasShirtless)
            {
                wasShirtless = shirtless;
                Helper.GameContent.InvalidateCache("Characters/Farmer/shirts");
                Helper.GameContent.InvalidateCache("Characters/Farmer/farmer_base");
                Monitor.Log(shirtless ? "Shirtless: bare torso." : "Shirt equipped: normal shirt.", LogLevel.Debug);
            }
        }

        private object GetPlayer()
        {
            if (game1Type == null)
            {
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    try
                    {
                        game1Type = assembly.GetType("StardewValley.Game1");
                    }
                    catch
                    {
                        game1Type = null;
                    }

                    if (game1Type != null)
                        break;
                }
            }

            return game1Type == null ? null : GetMemberValue(null, game1Type, "player");
        }

        private static object GetMemberValue(object instance, string name)
        {
            return instance == null ? null : GetMemberValue(instance, instance.GetType(), name);
        }

        private static object GetMemberValue(object instance, Type type, string name)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic
                | BindingFlags.Instance | BindingFlags.Static;

            FieldInfo field = type.GetField(name, flags);
            if (field != null)
                return field.GetValue(instance);

            PropertyInfo property = type.GetProperty(name, flags);
            if (property != null)
                return property.GetValue(instance);

            return null;
        }
    }
}
