using System;
using UnityEngine;
using UnityEngine.UI;
using Kind = FLow.FlowGame.BoosterKind;

namespace FLow
{
    public sealed partial class FlowGame
    {
        internal void StartSpeedTrial()
        {
            if (levelNumber == SpeedLevel && gameplaySpeed == 1 && !IsSpeedUnlocked(2))
                rewardedSpeed2 = true;
        }

        // RemoteConfigKey.unlockBoosterReward (0x1a) = "2" in resources.assets (0x361d554, RIDs 10829, 10849, 10869, 10889).
        internal const int UnlockBoosterReward = 2;
        private BoosterKind? freeTrial;

        internal static int GetUnlockBoosterReward()
        {
            try
            {
                if (RemoteConfig != null && RemoteConfig.TryGetString("unlockBoosterReward", out var raw) &&
                    !string.IsNullOrWhiteSpace(raw) &&
                    int.TryParse(raw.Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int val) &&
                    val >= 0)
                    return val;
            }
            catch (Exception) { }
            return UnlockBoosterReward;
        }

        internal void GrantTutorialTrial(BoosterKind kind)
        {
            if (levelNumber != BoosterLevel(kind) || freeTrial.HasValue) return;
            freeTrial = kind;
            int count = BoosterUses(kind);
            int reward = GetUnlockBoosterReward();
            PlayerPrefs.SetInt(BoosterUsesKey(kind), (int)Math.Min(int.MaxValue, (long)count + reward));
            PlayerPrefs.Save();
        }
    }

    public sealed partial class FlowUI
    {
        private enum Lesson { None, First, Speed, Ice, Swap, HiddenBlock, HiddenPixel, Keys, Cookie, Rocket, Big, HiddenBig }
        private Lesson lesson;
        private Kind? tutorialBooster;
        private RectTransform tutorialLayer, tutorialPanel, tutorialFocus, tutorialArrow, tutorialToast;
        private readonly RectTransform[] tutorialShade = new RectTransform[4];
        private Text tutorialName, tutorialBody, tutorialPrompt, tutorialReward;
        private Image tutorialArt;
        private RectTransform tutorialSample;
        private Button tutorialClose;
        private float toastRemaining;
        private bool TutorialOpen => tutorialLayer != null && tutorialLayer.gameObject.activeSelf;
        internal bool TeachingFirstMove => TutorialOpen && lesson == Lesson.First;
        private bool TeachingSpeed => TutorialOpen && lesson == Lesson.Speed;
        private static string LessonKey(Lesson value) => "FLow.Tutorial.Mechanic." + value;
        private static string TrialKey(Kind kind) => "FLow.Tutorial.Booster." + kind;

        private void ResetTutorials()
        {
            lesson = Lesson.None;
            tutorialBooster = null;
            toastRemaining = 0;
            if (tutorialLayer == null) return;
            if (tutorialLayer.parent != gameScreen) tutorialLayer.SetParent(gameScreen, false);
            ClearTutorialSample();
            tutorialLayer.gameObject.SetActive(false);
            tutorialToast.gameObject.SetActive(false);
        }

        // First appearances in Flow's campaign. Check the loaded layout as well,
        // so a replay without the mechanic doesn't teach a missing obstacle.
        private Lesson LessonFor(LevelDefinition level)
        {
            bool QueueHas(string kind) => Array.Exists(level.queueGrid.initialBlocks, p => p?.@class == kind);
            bool BoardHas(string kind) => Array.Exists(level.topGrid.blocks, p => p?.@class == kind);
            return game.LevelNumber switch
            {
                1 => Lesson.First,
                FlowGame.SpeedLevel => Lesson.Speed,
                6 when QueueHas("FreezeQueueBlockDef") => Lesson.Ice,
                9 when QueueHas("ColorSwapQueueBlockDef") => Lesson.Swap,
                26 when QueueHas("HiddenQueueBlockDef") => Lesson.HiddenBlock,
                41 when BoardHas("HiddenTopBlockDef") => Lesson.HiddenPixel,
                77 when QueueHas("LockQueueBlockDef") && BoardHas("KeyTopBlockDef") => Lesson.Keys,
                113 when level.topGrid.overlays != null && Array.Exists(level.topGrid.overlays,
                    p => p?.@class == "CookieOverlayDefinition") => Lesson.Cookie,
                146 when QueueHas("RocketQueueBlockDef") => Lesson.Rocket,
                197 when BoardHas("BigTopBlockDef") => Lesson.Big,
                224 when BoardHas("BigHiddenTopBlockDef") => Lesson.HiddenBig,
                _ => Lesson.None
            };
        }

        internal void BeginTutorials(LevelDefinition level)
        {
            ResetTutorials();
            lesson = LessonFor(level);
            if (lesson != Lesson.None && PlayerPrefs.HasKey(LessonKey(lesson))) lesson = Lesson.None;
            foreach (var badge in boosterStates)
                if (game.LevelNumber == FlowGame.BoosterLevel(badge.Kind) && !PlayerPrefs.HasKey(TrialKey(badge.Kind)))
                    tutorialBooster = badge.Kind;
            if (lesson == Lesson.None && !tutorialBooster.HasValue) return;
            if (tutorialLayer == null) BuildTutorial();
            tutorialLayer.SetAsLastSibling();
            tutorialLayer.gameObject.SetActive(true);
            if (lesson == Lesson.First || lesson == Lesson.Speed) ShowTutorialFocus();
            else ShowLesson();
        }

        private void BuildTutorial()
        {
            tutorialLayer = NewRect("Tutorial", gameScreen);
            Stretch(tutorialLayer);
            for (int i = 0; i < tutorialShade.Length; i++)
            {
                var shade = AddImage(tutorialLayer, "Tutorial shade", new Color(.06f,.03f,.09f,.72f), false);
                shade.raycastTarget = true;
                tutorialShade[i] = shade.rectTransform;
            }
            var area = NewRect("Lesson area", tutorialLayer);
            Place(area,.11f,.15f,.89f,.85f);
            tutorialPanel = RewardFrame(area,"Lesson panel","New mechanic");
            RegisterPopup(tutorialLayer, tutorialPanel);
            tutorialClose = AddIconButton(tutorialPanel, "Close lesson", closeIcon, .852f,.807f,1,.953f, ContinueLesson);
            tutorialName = SpeedCaption(tutorialPanel,"",38,.06f,.715f,.94f,.83f);
            tutorialArt = AddImage(tutorialPanel, "Lesson artwork", Color.white, false);
            tutorialArt.preserveAspect = true;
            Place(tutorialArt.rectTransform,.27f,.418f,.73f,.71f);
            tutorialBody = SpeedCaption(tutorialPanel,"",27,.085f,.215f,.915f,.412f);
            tutorialBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            AddHomeControl(tutorialPanel, "Continue lesson", null, "Continue", .19f,.076f,.81f,.21f, HomeTone.Lime, ContinueLesson);

            tutorialFocus = NewRect("Tutorial focus",tutorialLayer);
            Stretch(tutorialFocus);
            var bubble = AddToyPanel(tutorialFocus, "Instructions", .075f,.34f,.925f,.46f, FromHex("FFF5DE"),FromHex("D58442"));
            tutorialPrompt = SpeedCaption(bubble,"",29,.04f,.09f,.96f,.94f);
            var arrow = AddIcon(tutorialFocus,"play",0,0,1,1);
            arrow.color = Color.white;
            tutorialArrow = arrow.rectTransform;
            tutorialArrow.localRotation = Quaternion.Euler(0,0,-90);
            tutorialArrow.sizeDelta = new Vector2(58,58);
            tutorialToast = AddToyPanel(gameScreen, "Trial reward", .21f,.194f,.79f,.25f,FromHex("FFF5DE"),FromHex("D58442"));
            tutorialToast.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            tutorialReward = SpeedCaption(tutorialToast,"",25,.04f,.08f,.96f,.95f);
            tutorialToast.gameObject.SetActive(false);
        }

        private void ShowLesson()
        {
            ClearTutorialSample();
            bool booster = tutorialBooster.HasValue && lesson == Lesson.None;
            tutorialFocus.gameObject.SetActive(false);
            tutorialPanel.gameObject.SetActive(true);
            tutorialClose.gameObject.SetActive(!booster);
            tutorialPanel.Find("Title").GetComponent<Text>().text = booster ? "New Booster" : "New Mechanic";
            for (int i = 0; i < tutorialShade.Length; i++) tutorialShade[i].gameObject.SetActive(i == 0);
            Stretch(tutorialShade[0]);
            tutorialArt.color = Color.white;
            if (booster)
            {
                var kind = tutorialBooster.Value;
                tutorialName.text = FlowGame.BoosterName(kind);
                tutorialArt.sprite = boosterStates.Find(b => b.Kind == kind).Icon;
                tutorialBody.text = kind switch
                {
                    Kind.Slot => "Add one extra slot to the tray. You can do this once per level.",
                    Kind.SweetPick => "Pick an available slime from any of the three rows.",
                    Kind.Blaster => "Blast a portion of the pixels",
                    _ => "Tap a color to collect all available pixels of that color."
                };
            }
            else ShowMechanic();
            game.Audio.Play(FlowAudio.Cue.Unlock);
            PlayPopup(tutorialLayer);
        }

        private void ShowMechanic()
        {
            var (title, body, icon, color) = lesson switch
            {
                Lesson.Ice => ("Frozen Blocks", "Pick a front block in another column to melt one layer of ice on each frozen front block.", "snowflake","268ACA"),
                Lesson.Swap => ("Color Swap", "Pick a front block and the marked blocks swap colors and numbers. Check them before your next move.", "swap-arrow","14A567"),
                Lesson.HiddenBlock => ("Mystery Blocks", "A ? hides the slime's color and size. Pick the block to reveal the slime.", "QueueHidden","FFFFFF"),
                Lesson.HiddenPixel => ("Hidden Pixels", "Clear a path to the purple pixels to reveal their colors.", "QueueHidden","FFFFFF"),
                Lesson.Keys => ("Keys & Locks", "Collect key pixels with matching slimes to unlock blocks in the queue.", "key","F4A319"),
                Lesson.Cookie => ("Cookie Cover", "Clear pixels around the cookies. When the counter reaches zero, the covered pixels become available.", "candy","C78A49"),
                Lesson.Rocket => ("Rocket Hits", "Send orange rocket blocks to hit the gray covers. Clear the required hits to reveal the pixels underneath.", "blast","F57824"),
                Lesson.Big => ("Big Blocks", "Send matching slimes to clear the large block. Its number shows how many pixels remain.", "QueueBox","F64D55"),
                _ => ("Hidden Big Blocks", "Expose an edge of the purple block to reveal its color. Then send matching slimes.", "QueueBox","76549C")
            };
            tutorialName.text = title;
            tutorialBody.text = body;
            string sampleKind = lesson switch
            {
                Lesson.Ice => "FreezeQueueBlockDef",
                Lesson.Swap => "ColorSwapQueueBlockDef",
                Lesson.Rocket => "RocketQueueBlockDef",
                _ => null
            };
            if (sampleKind != null && ShowQueueSample(sampleKind)) return;
            if (!featureIcons.TryGetValue(icon, out var sprite))
            {
                sprite = icon.StartsWith("Queue",StringComparison.Ordinal) ? LoadFlowSprite(icon) : BuildSmoothIcon(icon);
                featureIcons.Add(icon, sprite);
            }
            tutorialArt.sprite = sprite;
            tutorialArt.color = FromHex(color);
        }

        private bool ShowQueueSample(string kind)
        {
            for (int column = 0; column < game.Queue.Columns; column++)
            for (int row = 0; game.Queue.Peek(column, row) is QueuePiece piece; row++)
            {
                if (piece.Kind != kind) continue;
                tutorialArt.enabled = false;
                tutorialSample = DecorateQueueTile(AddSquareTile(tutorialPanel, "Example block", .30f,.43f,.70f,.69f));
                var box = tutorialSample.GetComponent<Image>();
                box.raycastTarget = false;
                UpdateQueueCard(box, AddBoxNumber(tutorialSample, "Example count"), piece);
                return true;
            }
            return false;
        }

        private void ClearTutorialSample()
        {
            tutorialArt.enabled = true;
            if (tutorialSample == null) return;
            var box = tutorialSample.GetComponent<Image>();
            queueLights.Remove(box);
            iceOverlays.Remove(box);
            swapIcons.Remove(box);
            tutorialSample.parent.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(tutorialSample.parent.gameObject);
            tutorialSample = null;
        }

        private void ContinueLesson()
        {
            if (!TutorialOpen || !tutorialPanel.gameObject.activeSelf) return;
            if (lesson == Lesson.None) { ShowTutorialFocus(); return; }
            SaveLesson();
            if (tutorialBooster.HasValue) ShowLesson();
            else tutorialLayer.gameObject.SetActive(false);
        }

        private void SaveLesson()
        {
            PlayerPrefs.SetInt(LessonKey(lesson), 1);
            PlayerPrefs.Save();
            lesson = Lesson.None;
        }

        internal void FinishFirstMove()
        {
            SaveLesson();
            tutorialLayer.gameObject.SetActive(false);
        }

        private void ShowTutorialFocus()
        {
            tutorialPanel.gameObject.SetActive(false);
            tutorialFocus.gameObject.SetActive(true);
            foreach (var shade in tutorialShade) shade.gameObject.SetActive(true);
            tutorialPrompt.text = lesson switch
            {
                Lesson.First => "Tap a block in the front row.\nIts slime collects matching pixels!",
                Lesson.Speed => "Tap Speed to make your slimes\nmove faster!",
                _ => "Tap " + FlowGame.BoosterName(tutorialBooster.Value) + "\nTry it for free!"
            };
            Canvas.ForceUpdateCanvases();
            TickTutorial(0);
        }

        private void GuideSpeedChoice()
        {
            // Keep an active reward instead of forcing a slower tier on replay.
            if (game.GameplaySpeed > 1)
            {
                FinishSpeedLesson();
                return;
            }
            game.StartSpeedTrial();
            tutorialLayer.SetParent(speedMenu.parent, false);
            Stretch(tutorialLayer);
            tutorialPrompt.text = "Tap Use to try 1.5× speed\nfor free this level!";
            Canvas.ForceUpdateCanvases();
            TickTutorial(0);
        }

        private void FinishSpeedLesson()
        {
            SaveLesson();
            tutorialLayer.gameObject.SetActive(false);
            tutorialLayer.SetParent(gameScreen, false);
        }

        private bool TryTutorialBooster(Kind kind)
        {
            if (tutorialBooster != kind || lesson != Lesson.None || !tutorialFocus.gameObject.activeSelf ||
                IsScreenTransitioning || PlayerPrefs.HasKey(TrialKey(kind))) return false;
            tutorialBooster = null;
            tutorialLayer.gameObject.SetActive(false);
            game.GrantTutorialTrial(kind);
            PlayerPrefs.SetInt(TrialKey(kind), 1);
            PlayerPrefs.Save();
            tutorialReward.text = FlowGame.BoosterName(kind) + "  +" + FlowGame.GetUnlockBoosterReward();
            float bottom = kind == Kind.SweetPick || kind == Kind.Slot ? .42f : .194f;
            Place(tutorialToast, .21f, bottom, .79f, bottom + .056f);
            tutorialToast.gameObject.SetActive(true);
            toastRemaining = 1f;
            return true;
        }

        private void TickTutorial(float dt)
        {
            if (toastRemaining > 0)
            {
                toastRemaining -= dt;
                tutorialToast.SetAsLastSibling();
                if (toastRemaining <= 0) tutorialToast.gameObject.SetActive(false);
            }
            if (!TutorialOpen || !tutorialFocus.gameObject.activeSelf) return;
            var bounds = tutorialFocus.rect;
            if (bounds.width <= 0 || bounds.height <= 0) return;
            Vector2 Corner(RectTransform rect, Vector2 point) =>
                Rect.PointToNormalized(bounds, tutorialFocus.InverseTransformPoint(rect.TransformPoint(point)));
            RectTransform left, right;
            if (TeachingFirstMove)
            {
                left = queueImages[0].rectTransform;
                right = queueImages[queueImages.Count - 1].rectTransform;
            }
            else if (TeachingSpeed)
                left = right = tutorialLayer.parent == gameScreen
                    ? (RectTransform)speedButton.transform : (RectTransform)speedActions[1].transform.parent;
            else left = right = boosterStates.Find(b => b.Kind == tutorialBooster).Tile;
            var margin = new Vector2(7 / bounds.width, 7 / bounds.height);
            var lo = Corner(left,left.rect.min) - margin;
            var hi = Corner(right,right.rect.max) + margin;
            Place(tutorialShade[0],-1,-1,2,lo.y);
            Place(tutorialShade[1],-1,hi.y,2,2);
            Place(tutorialShade[2],-1,lo.y,lo.x,hi.y);
            Place(tutorialShade[3],hi.x,lo.y,2,hi.y);
            bool below = TeachingSpeed && tutorialLayer.parent == gameScreen;
            float bottom = below ? lo.y - 56 / bounds.height - .115f : hi.y + 56 / bounds.height;
            Place((RectTransform)tutorialPrompt.transform.parent,.075f,bottom,.925f,bottom+.115f);
            float x = TeachingSpeed && !below ? Mathf.Lerp(lo.x,hi.x,.685f) : (lo.x+hi.x)*.5f;
            tutorialArrow.anchorMin = tutorialArrow.anchorMax = new Vector2(x, below ? lo.y : hi.y);
            tutorialArrow.localRotation = Quaternion.Euler(0,0,below ? 90 : -90);
            tutorialArrow.anchoredPosition = (below ? Vector2.down : Vector2.up) * (26 + Mathf.Sin(Time.unscaledTime*6) * 6);
        }
    }
}
