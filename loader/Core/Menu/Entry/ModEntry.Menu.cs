using Godot;

namespace MelvorMods.Core;

// A standalone mod with pause-menu entries places them itself.
internal static partial class ModEntry
{
    static partial void StartMenu(SceneTree tree)
    {
        PauseMenus.Start();
        PauseMenus.OnTreeReady(tree);
    }

    static partial void MenuNodeAdded(Node node) => PauseMenus.OnNodeAdded(node);

    // Where the player looks for the mod, its entry says it is off and why, in place of the mod.
    static partial void ShowStoodDown(ModContext context, string reason) =>
        context.Menu.Add(
            context.Manifest.Name,
            new MenuPage(
                "Waiting for an update",
                () =>
                    new Label
                    {
                        Text =
                            $"{reason}, and this build no longer has everything it relies on. It stays off until "
                            + "an update for this game build.",
                        AutowrapMode = TextServer.AutowrapMode.WordSmart,
                        CustomMinimumSize = new Vector2(480, 0),
                    }
            )
        );
}
