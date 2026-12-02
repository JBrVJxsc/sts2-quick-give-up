using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens.PauseMenu;
using MegaCrit.Sts2.addons.mega_text;

namespace QuickGiveUp;

/// <summary>
/// Adds the Quick Give Up button directly under the vanilla Give Up button.
///
/// Each Harmony entry point is a guarded shell around a [NoInlining] worker, so a member missing on some game
/// build surfaces as a caught exception (button absent or disabled) and the vanilla pause menu keeps working.
/// </summary>
[HarmonyPatch]
internal static class PauseMenuPatches
{
    private const string ButtonName = "QuickGiveUpButton";

    [HarmonyPatch(typeof(NPauseMenu), "_Ready")]
    [HarmonyPostfix]
    private static void ReadyPostfix(Control ____buttonContainer, NPauseMenuButton ____giveUpButton, NBackButton ____backButton)
    {
        try
        {
            AddButton(____buttonContainer, ____giveUpButton, ____backButton);
        }
        catch (Exception e)
        {
            Log.Error($"[QuickGiveUp] Failed to create pause menu button: {e}");
        }
    }

    [HarmonyPatch(typeof(NPauseMenu), "Initialize")]
    [HarmonyPostfix]
    private static void InitializePostfix(Control ____buttonContainer)
    {
        try
        {
            RefreshButton(____buttonContainer);
        }
        catch (Exception e)
        {
            Log.Error($"[QuickGiveUp] Failed to refresh pause menu button: {e}");
            TryDisable(____buttonContainer);
        }
    }

    [HarmonyPatch(typeof(NPauseMenu), "CloseToMenu")]
    [HarmonyPrefix]
    private static void CloseToMenuPrefix(Control ____buttonContainer)
    {
        TryDisable(____buttonContainer);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void AddButton(Control container, NPauseMenuButton giveUpButton, NBackButton backButton)
    {
        if (container.GetNodeOrNull<NPauseMenuButton>(ButtonName) != null) return;

        // Duplicating Give Up itself inherits its red styling (its own HSV material and label outline colour).
        var button = (NPauseMenuButton)giveUpButton.Duplicate();
        button.Name = ButtonName;

        // Duplicate() shares the ShaderMaterial with Give Up, so hovering one would light up both.
        var image = button.GetNode<TextureRect>("ButtonImage");
        image.Material = (ShaderMaterial)image.Material.Duplicate();

        container.AddChild(button);
        container.MoveChild(button, giveUpButton.GetIndex() + 1);
        // Vanilla hides Give Up for multiplayer clients; never show ours where Give Up is hidden.
        button.Visible = giveUpButton.Visible;
        SetLabel(button);
        button.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ => OnPressed(container, backButton)));
        RebuildFocusChain(container);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RefreshButton(Control container)
    {
        var button = container.GetNodeOrNull<NPauseMenuButton>(ButtonName);
        if (button == null) return;

        // NPauseMenu only sets its labels in _Ready; re-applying ours each time the menu opens picks up a language
        // change made in Settings since then.
        SetLabel(button);

        var reason = GiveUpper.WhyCannotGiveUp();
        if (reason == null)
        {
            button.Enable();
        }
        else
        {
            button.Disable();
            Log.Info($"[QuickGiveUp] Disabled: {reason}");
        }
    }

    private static void TryDisable(Control container)
    {
        try
        {
            container.GetNodeOrNull<NPauseMenuButton>(ButtonName)?.Disable();
        }
        catch (Exception e)
        {
            Log.Error($"[QuickGiveUp] Failed to disable pause menu button: {e}");
        }
    }

    private static void SetLabel(NPauseMenuButton button)
    {
        button.GetNode<MegaLabel>("Label").SetTextAutoSize(Strings.Get(Strings.ButtonKey));
    }

    private static void OnPressed(Control container, NBackButton backButton)
    {
        _ = ConfirmAndGiveUpGuardedAsync(container, backButton);
    }

    /// <summary>
    /// Swallows and logs everything instead of using TaskHelper.RunSafely, which rethrows and reports to the
    /// game's Sentry: a mod failure is not a game crash and should not be filed as one.
    /// </summary>
    private static async Task ConfirmAndGiveUpGuardedAsync(Control container, NBackButton backButton)
    {
        try
        {
            await ConfirmAndGiveUpAsync(container, backButton);
        }
        catch (Exception e)
        {
            Log.Error($"[QuickGiveUp] Give up flow failed: {e}");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task ConfirmAndGiveUpAsync(Control container, NBackButton backButton)
    {
        if (GiveUpper.WhyCannotGiveUp() is { } reason)
        {
            Log.Warn($"[QuickGiveUp] Ignoring press: {reason}");
            return;
        }

        var modalContainer = NModalContainer.Instance;
        if (modalContainer == null || modalContainer.OpenModal != null)
        {
            // NModalContainer.Add silently refuses a second modal; showing ours would leave a detached popup whose
            // confirmation never completes.
            Log.Warn("[QuickGiveUp] Another modal is open, ignoring press");
            return;
        }
        var popup = NGenericPopup.Create();
        if (popup == null) return;
        modalContainer.Add(popup);

        // WaitForConfirmation only takes loc-table keys. It wires the buttons and sets placeholder text
        // synchronously before returning, so the raw-string SetText overload below overwrites it before the first
        // frame is drawn.
        var confirmation = popup.WaitForConfirmation(
            body: new LocString("main_menu_ui", "ABANDON_RUN_CONFIRMATION.body"),
            header: new LocString("main_menu_ui", "ABANDON_RUN_CONFIRMATION.header"),
            noButton: new LocString("main_menu_ui", "GENERIC_POPUP.cancel"),
            yesButton: new LocString("main_menu_ui", "GENERIC_POPUP.confirm"));
        popup.GetNode<NVerticalPopup>("VerticalPopup").SetText(
            Strings.Get(Strings.HeaderKey),
            Strings.Get(Strings.BodyKey));

        if (!await confirmation)
        {
            Log.Info("[QuickGiveUp] Cancelled");
            return;
        }

        // Re-check: the run may have ended (e.g. died to a delayed effect) while the popup was open.
        if (GiveUpper.WhyCannotGiveUp() is { } lateReason)
        {
            Log.Warn($"[QuickGiveUp] Aborted after confirm: {lateReason}");
            return;
        }

        await GiveUpper.GiveUpAsync(lockUi: () => LockPauseMenu(container, backButton));
    }

    /// <summary>
    /// Disables every pause-menu control, as NPauseMenu.CloseToMenu does before leaving the run. Back lives
    /// outside the button container but must be locked too: it closes the menu, which unpauses combat. There is
    /// no unlock, because once giving up starts the pause menu is freed with the run.
    /// </summary>
    private static void LockPauseMenu(Control container, NBackButton backButton)
    {
        foreach (var button in container.GetChildren().OfType<NPauseMenuButton>())
        {
            button.Disable();
        }
        if (GodotObject.IsInstanceValid(backButton)) backButton.Disable();
    }

    private static void RebuildFocusChain(Control container)
    {
        List<NPauseMenuButton> buttons = container.GetChildren().OfType<NPauseMenuButton>().Where(b => b.Visible).ToList();
        for (var i = 0; i < buttons.Count; i++)
        {
            var self = buttons[i].GetPath();
            buttons[i].FocusNeighborLeft = self;
            buttons[i].FocusNeighborRight = self;
            buttons[i].FocusNeighborTop = buttons[i > 0 ? i - 1 : buttons.Count - 1].GetPath();
            buttons[i].FocusNeighborBottom = buttons[i < buttons.Count - 1 ? i + 1 : 0].GetPath();
        }
    }
}
