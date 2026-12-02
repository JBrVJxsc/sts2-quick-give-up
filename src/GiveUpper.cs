using System;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;

namespace QuickGiveUp;

/// <summary>
/// Ends the current run and returns to the main menu with nothing recorded.
///
/// Vanilla Give Up (RunManager.Abandon) kills the player, which runs the death screen and records a loss in run
/// history and progress. This does what Save and Quit does (NGame.ReturnToMainMenu: fade, CleanUp, load the main
/// menu, none of which records anything) and deletes the run save first, so the main menu has no Continue.
/// </summary>
internal static class GiveUpper
{
    private static bool _isGivingUp;

    public static string? WhyCannotGiveUp()
    {
        if (_isGivingUp) return "already giving up";

        var runManager = RunManager.Instance;
        if (runManager == null || !runManager.IsInProgress) return "no run in progress";

        // Deleting the run save is only well-defined for a run this machine owns outright. Multiplayer saves and
        // host/client roles are out of scope; vanilla Give Up still covers co-op.
        if (runManager.NetService?.Type != NetGameType.Singleplayer) return "not a singleplayer run";
        if (runManager.IsGameOver) return "run is already over";
        // True before IsGameOver on a victory: the run's result has already been written, so there is nothing
        // left to give up.
        if (runManager.HasRunEnded) return "run has already ended";

        return null;
    }

    public static async Task GiveUpAsync(Action lockUi)
    {
        if (_isGivingUp)
        {
            Log.Info("[QuickGiveUp] Already giving up, ignoring request");
            return;
        }

        var game = NGame.Instance;
        if (game == null)
        {
            Log.Error("[QuickGiveUp] NGame.Instance is null, cannot give up");
            return;
        }

        _isGivingUp = true;
        var tornDown = false;
        try
        {
            // The fade only swallows mouse input once it completes, so lock every pause-menu control (including
            // Back, which would close the menu and unpause combat) first, as the game's own Save and Quit does.
            lockUi();

            NRunMusicController.Instance?.StopMusic();
            await game.Transition.FadeOut();

            // Order matters. Pausing only stops the combat turn loop, not the action executor, so a combat-win
            // save (and its OnEnded / history writes if the player dies) can still start until CleanUp() sets
            // RunManager.ShouldSave to false. After that, RunSaveManager.SaveRun refuses to write. So: tear down
            // first, let any save that was already past that gate finish, and only then delete the files.
            tornDown = true;
            RunManager.Instance.CleanUp();

            var pendingSave = SaveManager.Instance.CurrentRunSaveTask;
            if (pendingSave != null)
            {
                Log.Info("[QuickGiveUp] Waiting for an in-progress run save to finish");
                try
                {
                    await pendingSave;
                }
                catch (Exception e)
                {
                    Log.Warn($"[QuickGiveUp] In-progress save failed, deleting the run anyway: {e.Message}");
                }
            }

            SaveManager.Instance.DeleteCurrentRun();
            Log.Info("[QuickGiveUp] Run save deleted, returning to the main menu");

            // The screen is already black and the run already cleaned up, so ReturnToMainMenu's own FadeOut and
            // CleanUp return immediately; it just loads the main menu, which finds no run save.
            await game.ReturnToMainMenu();
        }
        catch (Exception e)
        {
            Log.Error($"[QuickGiveUp] Give up failed (tornDown={tornDown}): {e}");
            try
            {
                RunManager.Instance.CleanUp();
            }
            catch (Exception cleanupError)
            {
                Log.Error($"[QuickGiveUp] Cleanup after failed give up also failed: {cleanupError}");
            }
            await game.ReturnToMainMenuWithInternalError(e);
        }
        finally
        {
            _isGivingUp = false;
        }
    }
}
