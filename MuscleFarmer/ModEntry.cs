using System;
using System.Reflection;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace MuscleFarmer
{
    // Original code by Hector Gonzalez.
    // When no shirt is equipped, the game draws a white undershirt from
    // the shirts spritesheet. This mod makes that sheet transparent only
    // while the player is shirtless, so the muscular torso shows; as soon
    // as a shirt is equipped the normal sheet is restored and the shirt
    // is visible again.
    //
    // The player, their equipped shirt and the XNA Rectangle used by
    // PatchImage are accessed through reflection so this project only
    // references SMAPI (StardewModdingAPI.dll) and can be compiled in CI
    // without the game or MonoGame DLLs.
    public class ModEntry : Mod
    {
        private IRawTextureData transparentShirts;
        private bool wasShirtless;
        private Type game1Type;

        public override void Entry(IModHelper helper)
        {
            this.transparentShirts = helper.ModContent.Load<IRawTextureData>("assets/transparent_shirts.png");
            helper.Events.Content.AssetRequested += this.OnAssetRequested;
            helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
            helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        }

        private bool IsShirtless()
        {
            if (!Context.IsWorldReady)
                return false;

            // Equivalent to: Game1.player.shirtItem.Value == null
            object player = this.GetPlayer();
            if (player == null)
                return false;

            object shirtItem = GetMemberValue(player, "shirtItem");
            object shirt = shirtItem == null ? null : GetMemberValue(shirtItem, "Value");
            return shirt == null;
        }

        private void OnAssetRequested(object sender, AssetRequestedEventArgs e)
        {
            if (!e.NameWithoutLocale.IsEquivalentTo("Characters/Farmer/shirts"))
                return;

            if (!this.IsShirtless())
                return;

            e.Edit(asset =>
            {
                // Equivalent to:
                // asset.AsImage().PatchImage(this.transparentShirts,
                //     targetArea: new Rectangle(0, 0, this.transparentShirts.Width, this.transparentShirts.Height),
                //     patchMode: PatchMode.Replace);
                object editor = asset.AsImage();
                MethodInfo patchImage = editor.GetType().GetMethod("PatchImage");
                ParameterInfo[] parameters = patchImage.GetParameters();
                object[] args = new object[parameters.Length];
                for (int i = 0; i < parameters.Length; i++)
                {
                    if (parameters[i].Name == "source")
                        args[i] = this.transparentShirts;
                    else if (parameters[i].Name == "targetArea")
                        args[i] = CreateRectangle(parameters[i].ParameterType, this.transparentShirts.Width, this.transparentShirts.Height);
                    else if (parameters[i].Name == "patchMode")
                        args[i] = PatchMode.Replace;
                    else
                        args[i] = null;
                }
                patchImage.Invoke(editor, args);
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
            }
        }

        private object GetPlayer()
        {
            if (this.game1Type == null)
            {
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    try
                    {
                        this.game1Type = assembly.GetType("StardewValley.Game1");
                    }
                    catch
                    {
                        this.game1Type = null;
                    }

                    if (this.game1Type != null)
                        break;
                }
            }

            return this.game1Type == null ? null : GetMemberValue(null, this.game1Type, "player");
        }

        private static object CreateRectangle(Type parameterType, int width, int height)
        {
            Type rectangleType = Nullable.GetUnderlyingType(parameterType) ?? parameterType;
            object rectangle = Activator.CreateInstance(rectangleType, 0, 0, width, height);
            return rectangleType == parameterType
                ? rectangle
                : Activator.CreateInstance(parameterType, rectangle);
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
