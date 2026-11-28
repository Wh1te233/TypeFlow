using System;
using System.Collections.Generic;
using System.IO;
using KeyLabel = SkyHook.KeyLabel;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityModManagerNet;

namespace TypeFlow
{
    internal sealed class NativeChart
    {
        private readonly string levelPath;
        private readonly PassageDeck passages;
        private readonly UnityModManager.ModEntry.ModLogger logger;
        private readonly List<AnyKeyCode> nativeKeys = new List<AnyKeyCode>();
        private readonly HashSet<char> checkedKeys = new HashSet<char>();
        private readonly ChartHud hud = new ChartHud();
        private readonly KeyOverlay keyOverlay = new KeyOverlay();
        private readonly TypeFlowSettings settings;
        private BeatSequence sequence;
        private scrController attemptController;
        private bool officialAttempt;
        private scrPlayer inputPlayer;
        private int inputFloor;
        private int? filteredCount;
        private bool hitIssued;
        private bool loggedFirstHit;
        private bool launchRequested;
        private string launchError;
        private bool loggedWrongKey;
        private bool loggedMiss;

        public NativeChart(string directory, UnityModManager.ModEntry.ModLogger logger, TypeFlowSettings settings)
        {
            string chartDirectory = Path.GetFullPath(Path.Combine(directory, "Chart"));
            levelPath = Path.Combine(chartDirectory, "main.adofai");
            passages = new PassageDeck(File.ReadAllText(Path.Combine(chartDirectory, "passages.txt")), new System.Random());
            this.logger = logger;
            this.settings = settings;
        }

        public bool Enabled { get; set; }

        private bool IsPlayingChart => Enabled && attemptController != null &&
            attemptController == ADOBase.controller && !attemptController.exitingToMainMenu;

        public void PrepareAttempt(scrController controller)
        {
            attemptController = null;
            if (!controller.gameworld || controller.isPuzzleRoom || controller.benchmarkMode ||
                scrController.coopMode || ADOBase.isLevelEditor)
                return;

            var customLevel = ADOBase.customLevel;
            bool practiceChart = customLevel != null && !GCS.loadCustomFromBundle &&
                string.Equals(levelPath, customLevel.levelPath, StringComparison.OrdinalIgnoreCase);
            string levelName = controller.levelName ?? string.Empty;
            int separator = levelName.IndexOf('-');
            officialAttempt = ADOBase.isOfficialLevel && separator > 0 &&
                ADOBase.worldData.ContainsKey(levelName.Substring(0, separator));
            if (!practiceChart && !officialAttempt)
                return;

            sequence = passages.Draw();
            attemptController = controller;
            keyOverlay.Reset();
            loggedFirstHit = false;
            logger.Log(officialAttempt ? $"Selected a TypeFlow passage for official level {levelName}." :
                $"Selected a TypeFlow passage for the {passages.BeatCount}-beat practice chart.");
        }

        public void DrawLaunchButton()
        {
            GUILayout.Label("Choose an official level in the game and type each highlighted key on the beat.");
            settings.ShowKeyOverlay = GUILayout.Toggle(settings.ShowKeyOverlay, "Show pressed keys");
            bool ready = SceneManager.GetActiveScene().name == "scnLevelSelect" && ADOBase.controller != null;
            if (ready && GUILayout.Button("Play TypeFlow practice chart"))
                launchRequested = true;
            if (launchError != null)
                GUILayout.Label(launchError);
        }

        public void SaveSettings(UnityModManager.ModEntry entry) => settings.Save(entry);

        public void LaunchIfRequested()
        {
            if (!launchRequested)
                return;
            launchRequested = false;
            launchError = null;
            if (!File.Exists(levelPath) || !File.Exists(Path.Combine(Path.GetDirectoryName(levelPath), "pulse.ogg")))
            {
                launchError = "The TypeFlow chart or audio file is missing.";
                logger.Log(launchError);
                return;
            }

            if (SceneManager.GetActiveScene().name != "scnLevelSelect" || ADOBase.controller == null)
                return;
            UnityModManager.UI.Instance.ToggleWindow(false);
            GCS.internalLevelName = null;
            GCS.customLevelId = null;
            GCS.customLevelIndex = 0;
            GCS.speedTrialMode = false;
            GCS.nextSpeedRun = 1f;
            GCS.checkpointNum = 0;
            GCS.useNoFail = false;
            RDC.auto = false;
            ADOBase.controller.LoadCustomLevel(levelPath);
        }

        public void DrawGameplay()
        {
            if (!IsPlayingChart || attemptController.paused || Event.current.type != EventType.Repaint)
                return;
            if (officialAttempt)
            {
                var floor = attemptController.playerOne.currFloor;
                if (floor == null || floor.nextfloor == null || floor.freeroam || floor.holdLength >= 0)
                    return;
            }
            hud.Draw(sequence);
            if (settings.ShowKeyOverlay)
                keyOverlay.Draw(scrUIController.instance?.txtLevelName?.font);
        }

        public void BeginInput(scrPlayer player)
        {
            inputPlayer = null;
            if (!IsPlayingChart || player.currFloor == null)
                return;
            inputPlayer = player;
            filteredCount = null;
            hitIssued = false;
        }

        public void EndInput() => inputPlayer = null;

        public int FilterInput(scrPlayer player, int nativeCount)
        {
            if (!ReferenceEquals(inputPlayer, player) || (officialAttempt && !IsTypingFloor(player)))
                return nativeCount;
            if (filteredCount.HasValue)
                return filteredCount.Value;
            inputFloor = player.currFloor.seqID;
            if (nativeCount == 0 || sequence.Complete || (!officialAttempt && inputFloor != sequence.Position))
                return 0;

            RDInput.GetMainPressKeys(nativeKeys);
            checkedKeys.Clear();
            bool approved = false;
            foreach (AnyKeyCode nativeKey in nativeKeys)
            {
                char? key = ReadKey(nativeKey);
                if (key.HasValue && checkedKeys.Add(key.Value))
                {
                    if (settings.ShowKeyOverlay)
                        keyOverlay.Press(key.Value);
                    approved |= sequence.CheckKey(key.Value);
                }
            }
            if (!loggedWrongKey && sequence.LastWrongKey.HasValue)
            {
                loggedWrongKey = true;
                logger.Log("Wrong character rejected before native timing.");
            }

            filteredCount = approved ? 1 : 0;
            return filteredCount.Value;
        }

        private static bool IsTypingFloor(scrPlayer player)
        {
            var floor = player.currFloor;
            return !player.auto && floor != null && floor.nextfloor != null &&
                !floor.nextfloor.auto && !floor.midSpin && !floor.freeroam && floor.holdLength < 0;
        }

        public bool AllowHit(scrPlayer player, bool automatic, out bool tracked)
        {
            tracked = false;
            if (!ReferenceEquals(inputPlayer, player))
                return true;
            if (officialAttempt && (automatic || !IsTypingFloor(player)))
                return true;
            if (automatic || hitIssued || filteredCount != 1 || player.currFloor.seqID != inputFloor)
                return false;
            tracked = hitIssued = true;
            return true;
        }

        public void HitReturned(scrPlayer player, bool success)
        {
            var floor = player.currFloor;
            int currentFloor = floor == null ? inputFloor : floor.seqID;
            bool advanced = officialAttempt ? success && currentFloor != inputFloor && sequence.Advance() :
                sequence.RecordNativeHit(inputFloor, currentFloor, success);
            if (advanced)
            {
                if (!loggedFirstHit)
                {
                    loggedFirstHit = true;
                    logger.Log($"First character accepted by native timing. Landed on floor {currentFloor}.");
                }
                if (sequence.Complete)
                {
                    logger.Log($"Completed a TypeFlow passage of {sequence.Position} characters.");
                    if (officialAttempt && floor != null && floor.nextfloor != null && !floor.checkIsPortal)
                        sequence = passages.Draw();
                }
            }
            else if (!loggedMiss && !success)
            {
                loggedMiss = true;
                logger.Log("Native timing rejected a matching key. Text stayed on the same character.");
            }
        }

        private static char? ReadKey(AnyKeyCode input)
        {
            if (input.value is KeyCode key)
            {
                if (key >= KeyCode.A && key <= KeyCode.Z)
                    return (char)('a' + (int)key - (int)KeyCode.A);
                if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9)
                    return (char)('0' + (int)key - (int)KeyCode.Alpha0);
                if (key == KeyCode.Space)
                    return ' ';
            }
            if (input.value is AsyncKeyCode asyncKey)
            {
                switch (asyncKey.label)
                {
                    case KeyLabel.Space: return ' ';
                    case KeyLabel.Alpha0: return '0';
                }
                if (asyncKey.label >= KeyLabel.Alpha1 && asyncKey.label <= KeyLabel.Alpha9)
                    return (char)('1' + (int)asyncKey.label - (int)KeyLabel.Alpha1);
                string name = asyncKey.label.ToString();
                if (name.Length == 1 && name[0] >= 'A' && name[0] <= 'Z')
                    return char.ToLowerInvariant(name[0]);
            }
            return null;
        }
    }
}
