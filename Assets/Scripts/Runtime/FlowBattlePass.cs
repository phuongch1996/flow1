using System;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowGame
    {
        internal readonly struct Prize
        {
            public readonly int Type, Amount;
            public Prize(int type, int amount) { Type = type; Amount = amount; }
            public override string ToString() => Type switch
            {
                1 => Amount + " gold",
                3 => Amount >= 1440 && Amount % 1440 == 0 ? "Infinite hearts " + (Amount / 1440) + "d" : "Infinite hearts " + Amount + "m",
                17 => Amount >= 1440 && Amount % 1440 == 0 ? "Speed 2× " + (Amount / 1440) + "d" : "Speed 2× " + Amount + "m",
                15 => "Avatar "+Amount,
                16 => "Frame "+Amount,
                18 => "Max hearts +3",
                19 => Amount + "d Unlimited 2×",
                >=53 and <=56 => Amount switch {
                    1=>"Basic Pack",2=>"Rare Pack",3=>"Epic Pack",4=>"Special Pack",_=>"Unknown pack"
                },
                _ => Amount + "x " + BoosterName((BoosterKind)(Type - 8))
            };
        }

        internal sealed class Tier
        {
            public readonly int Cost;
            public readonly Prize[] Free, Premium;
            public Tier(int cost, Prize[] free, Prize[] premium)
            {
                Cost = cost;
                Free = free;
                Premium = premium;
            }
        }

        internal static readonly Tier[] Tiers =
        {
            new Tier(0, new[] { new Prize(3, 15) }, new[] { new Prize(18, 1) }),
            new Tier(1, new[] { new Prize(1, 100) }, new[] { new Prize(1, 200) }),
            new Tier(2, new[] { new Prize(17, 10) }, new[] { new Prize(17, 20) }),
            new Tier(3, new[] { new Prize(8, 1) }, new[] { new Prize(8, 2) }),
            new Tier(4, new[] { new Prize(3, 20) }, new[] { new Prize(3, 30) }),
            new Tier(5, new[] { new Prize(1, 100), new Prize(8, 1) }, new[] { new Prize(1, 200), new Prize(8, 2), new Prize(17, 10) }),
            new Tier(6, new[] { new Prize(1, 100) }, new[] { new Prize(1, 250) }),
            new Tier(7, new[] { new Prize(17, 10) }, new[] { new Prize(17, 20) }),
            new Tier(8, new[] { new Prize(9, 1) }, new[] { new Prize(9, 2) }),
            new Tier(9, new[] { new Prize(3, 20) }, new[] { new Prize(3, 45) }),
            new Tier(10, new[] { new Prize(1, 200), new Prize(9, 1) }, new[] { new Prize(1, 400), new Prize(8, 1), new Prize(9, 1), new Prize(17, 20) }),
            new Tier(11, new[] { new Prize(1, 150) }, new[] { new Prize(1, 300) }),
            new Tier(12, new[] { new Prize(3, 30) }, new[] { new Prize(3, 45) }),
            new Tier(13, new[] { new Prize(11, 1) }, new[] { new Prize(11, 2) }),
            new Tier(13, new[] { new Prize(1, 200) }, new[] { new Prize(1, 400) }),
            new Tier(15, new[] { new Prize(1, 200), new Prize(11, 1) }, new[] { new Prize(1, 400), new Prize(9, 1), new Prize(11, 1), new Prize(3, 30) }),
            new Tier(15, new[] { new Prize(3, 30) }, new[] { new Prize(3, 60) }),
            new Tier(15, new[] { new Prize(1, 150) }, new[] { new Prize(10, 1) }),
            new Tier(15, new[] { new Prize(3, 30) }, new[] { new Prize(11, 2) }),
            new Tier(15, new[] { new Prize(1, 200) }, new[] { new Prize(17, 30) }),
            new Tier(18, new[] { new Prize(1, 200), new Prize(8, 1), new Prize(9, 1), new Prize(17, 5) }, new[] { new Prize(1, 400), new Prize(8, 1), new Prize(11, 1), new Prize(17, 20) }),
            new Tier(18, new[] { new Prize(11, 1) }, new[] { new Prize(10, 1) }),
            new Tier(20, new[] { new Prize(3, 45) }, new[] { new Prize(3, 60) }),
            new Tier(20, new[] { new Prize(1, 200) }, new[] { new Prize(1, 350) }),
            new Tier(20, new[] { new Prize(17, 15) }, new[] { new Prize(9, 2) }),
            new Tier(20, new[] { new Prize(1, 200), new Prize(8, 1), new Prize(9, 1), new Prize(17, 10) }, new[] { new Prize(1, 400), new Prize(8, 1), new Prize(9, 1), new Prize(11, 1) }),
            new Tier(20, new[] { new Prize(3, 45) }, new[] { new Prize(17, 40) }),
            new Tier(20, new[] { new Prize(1, 200) }, new[] { new Prize(3, 60) }),
            new Tier(20, new[] { new Prize(17, 10) }, new[] { new Prize(9, 2) }),
            new Tier(20, new[] { new Prize(3, 45) }, new[] { new Prize(11, 1) }),
            new Tier(25, new[] { new Prize(1, 300), new Prize(8, 1), new Prize(9, 1), new Prize(11, 1), new Prize(17, 15) }, new[] { new Prize(1, 1000), new Prize(8, 2), new Prize(11, 2), new Prize(10, 2), new Prize(17, 40) }),
        };

        // BattlePassManager..cctor (0xc68ba0) & GPGameWinState.BattlePassKeyCollectTemp (RID 11038):
        // Normal = 1 key, Hard = 3 keys, Extreme = 5 keys; Bonus Bank = 10 keys -> 125 gold (cap 5000), 30 days.
        internal static int PassKeysForDifficulty(int difficulty) => difficulty switch
        {
            2 => 5,
            1 => 3,
            _ => 1
        };
        internal const int KeysPerWin = 1;
        internal const int SeasonDays = 30, BankStep = 10, BankCoins = 125, BankCap = 5000;
        private const string PassTutorialKey = "FLow.Tutorial.BattlePass";
        private const string PassFlyKeysKey = "FLow.Pass.PendingFlyKeys";
        internal bool PassTutorialSeen => PlayerPrefs.GetInt(PassTutorialKey, 0) != 0;
        internal int PendingPassFlyKeys => PlayerPrefs.GetInt(PassFlyKeysKey, 0);
        internal int ConsumePassFlyKeys()
        {
            int n = PendingPassFlyKeys;
            if (n > 0) { PlayerPrefs.SetInt(PassFlyKeysKey, 0); PlayerPrefs.Save(); }
            return n;
        }
        internal void MarkPassTutorialSeen()
        {
            PlayerPrefs.SetInt(PassTutorialKey, 1);
            PlayerPrefs.Save();
        }
        const string PassKey = "FLow.Pass.v1";
        [Serializable]
        sealed class Season
        {
            public long end;
            public int stage, apples, freeMask, premiumMask; // Keep the original JSON field for key balances.
            public bool premium, bonusBankClaimed;
        }

        Season season;
        long infiniteUntil;
        internal int HeartLimit => MaxHearts + (PassUnlocked && season != null && Remaining > 0 && (season.premiumMask & 1) != 0 ? 3 : 0);
        internal long InfiniteSeconds => Math.Max(0, infiniteUntil - UtcSeconds);
        internal int Stage => season?.stage ?? 0;
        internal bool Premium => PassUnlocked && season != null && season.premium;
        internal long Remaining => PassUnlocked && season != null ? Math.Max(0, season.end - EventNow) : 0;
        internal int Bank => Stage == Tiers.Length - 1 ? Math.Min(BankCap, season.apples / BankStep * BankCoins) : 0;
        internal bool BonusBankClaimed => season != null && season.bonusBankClaimed;
        // BattlePassManager.CanClaimBonusBank (RID 11624): Stage >= max && Bank >= TargetBonusBankCoin && !claimed && Premium.
        internal bool CanClaimBonusBank => PassUnlocked && Premium && Remaining > 0 && Stage == Tiers.Length - 1 && Bank >= BankCap && !season.bonusBankClaimed;
        internal float PassFill => !PassUnlocked ? 0f : Stage == Tiers.Length - 1 ? (float)Bank / BankCap : (float)season.apples / Tiers[Stage + 1].Cost;
        internal string Progress => !PassUnlocked ? "" : Stage == Tiers.Length - 1
            ? Bank + "/" + BankCap
            : season.apples + "/" + Tiers[Stage + 1].Cost;

        void SavePass()
        {
            if (season == null)
            {
                PlayerPrefs.DeleteKey(PassKey);
                PlayerPrefs.DeleteKey(PassKey + ".mirror");
                return;
            }
            string payload = JsonUtility.ToJson(season);
            PlayerPrefs.SetString(PassKey, payload);
            PlayerPrefs.SetString(PassKey + ".mirror", payload);
        }
        void LoadPass()
        {
            long.TryParse(PlayerPrefs.GetString(PassKey + ".Life"), out infiniteUntil);
            season = null;
            foreach (var key in new[] { PassKey, PassKey + ".mirror" })
            {
                if (!PlayerPrefs.HasKey(key)) continue;
                string json = PlayerPrefs.GetString(key, "");
                if (string.IsNullOrWhiteSpace(json) || json.Trim() == "{}") continue;
                try
                {
                    var loaded = JsonUtility.FromJson<Season>(json);
                    if (loaded != null && loaded.end > 0)
                    {
                        season = loaded;
                        if (key != PassKey) { PlayerPrefs.SetString(PassKey, json); PlayerPrefs.Save(); }
                        break;
                    }
                }
                catch (ArgumentException) { }
            }
            RefreshSeason();
        }

        internal void RefreshSeason()
        {
            if (!PassUnlocked) return;
            if (season != null && Remaining > 0) return;
            if (season != null)
            {
                int before = gold;
                int payout = Premium && !season.bonusBankClaimed ? Bank : 0;
                for (int i = 0; i <= Stage; i++)
                {
                    GrantTrack(i, false);
                    GrantTrack(i, true);
                }
                if (payout > 0) AddPassGold(payout);
                PlayerPrefs.SetInt(PassKey + ".Summary", payout + 1);
                PlayerPrefs.SetInt(PassKey + ".SummaryGold", gold - before);
            }
            season = new Season { end = EventNow + SeasonDays * 86400L };
            SavePass();
            PlayerPrefs.Save();
        }

        internal bool HasSeasonSummary => PlayerPrefs.HasKey(PassKey + ".Summary");
        internal int TakeSeasonSummary(out int receivedGold)
        {
            int result = PlayerPrefs.GetInt(PassKey + ".Summary") - 1;
            receivedGold = PlayerPrefs.GetInt(PassKey + ".SummaryGold", Math.Max(0, result));
            if (result >= 0)
            {
                PlayerPrefs.DeleteKey(PassKey + ".Summary");
                PlayerPrefs.DeleteKey(PassKey + ".SummaryGold");
                PlayerPrefs.Save();
            }
            return result;
        }

        int AdvancePass(int difficulty = 0)
        {
            RefreshSeason();
            int gained = PassKeysForDifficulty(difficulty);
            season.apples += gained;
            while (Stage + 1 < Tiers.Length && season.apples >= Tiers[Stage + 1].Cost)
            {
                season.stage++;
                season.apples -= Tiers[Stage].Cost;
            }
            season.apples = Math.Min(season.apples, BankCap / BankCoins * BankStep);
            PlayerPrefs.SetInt(PassFlyKeysKey, PendingPassFlyKeys + gained);
            SavePass();
            return gained;
        }

        internal bool Taken(int index, bool paid) =>
            PassUnlocked && ((paid ? season.premiumMask : season.freeMask) & (1 << index)) != 0;

        internal int FirstClaimableStage()
        {
            if (Remaining == 0) return -1;
            for (int i = 0; i <= Stage; i++)
                if (!Taken(i,false) || (Premium && !Taken(i,true))) return i;
            return -1;
        }

        internal bool Claim(int index, bool paid)
        {
            if (Remaining == 0 || !GrantTrack(index, paid)) return false;
            SavePass();
            PlayerPrefs.Save();
            return true;
        }

        // BattlePassBonusBank.OnClaimBtnClick (RID 11540 / RID 11660).
        internal bool TryClaimBonusBank()
        {
            RefreshSeason();
            if (!CanClaimBonusBank) return false;
            season.bonusBankClaimed = true;
            AddPassGold(Bank);
            SavePass();
            PlayerPrefs.Save();
            return true;
        }

        internal void TestPremium()
        {
            if (!TestMode || Remaining == 0) return;
            season.premium = true;
            // Stage 0 Premium (Max hearts +3) unlocks immediately when activating Food Pass.
            GrantTrack(0, true);
            SavePass();
            PlayerPrefs.Save();
            RefreshHeartDisplay(true);
        }

        void AddPassGold(int amount) => SetGold((int)Math.Min(int.MaxValue, (long)gold + amount));

        bool GrantTrack(int index, bool paid)
        {
            if (index < 0 || index > Stage || (paid && !Premium) || Taken(index, paid)) return false;
            if (paid) season.premiumMask |= 1 << index;
            else season.freeMask |= 1 << index;
            GrantPrizes(paid ? Tiers[index].Premium : Tiers[index].Free);
            return true;
        }

        private void GrantPrizes(Prize[] prizes,bool savePacks=true)
        {
            foreach (var item in prizes)
            {
                int amount = item.Amount;
                switch (item.Type)
                {
                    case 1: AddPassGold(amount); break;
                    case 3:
                        infiniteUntil = Math.Max(infiniteUntil, UtcSeconds) + amount * 60;
                        PlayerPrefs.SetString(PassKey + ".Life", infiniteUntil.ToString());
                        break;
                    // GameRewardManager.OnApplyReward (RID 7472) indexes the catalog by amount.
                    case >=53 and <=56:
                        if(amount<1 || amount>packCatalog.packs.Length)
                            throw new ArgumentOutOfRangeException(nameof(amount),"Invalid album pack index");
                        GrantAlbumPack(packCatalog.packs[amount-1].id);
                        if(savePacks)SaveEvents();
                        break;
                    case 15:
                    case 16:
                        if (Live != null && amount >= 0 && amount < 31) Live.albumCosmetics |= 1 << amount;
                        break;
                    case 17: GrantDoubleSpeed(amount); break;
                    case 18: break; // HeartLimit reads the premium stage-zero flag.
                    case 19: AddUnlimitedSpeedUp(amount); break;
                    default:
                        var kind = (BoosterKind)(item.Type - 8);
                        PlayerPrefs.SetInt(BoosterUsesKey(kind), (int)Math.Min(int.MaxValue, (long)BoosterUses(kind) + amount));
                        break;
                }
            }
        }
    }
    public sealed partial class FlowUI
    {
        Action openPass;
        Action tickPass;
        CanvasGroup passCanvas;
        Image passBackground;

        // Top-left coordinates in the 736-wide design. All tracks share a fixed pitch.
        const float PassWidth = 736f, TierHeight = 242f;
        static void PassBox(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = new Vector2(width,height);
            rect.anchoredPosition = new Vector2(x + width*.5f,-y - height*.5f);
        }

        sealed class PassSkin
        {
            public readonly Font Font = Resources.Load<Font>("Flow/BattlePass/LilitaOne-Regular");
            public readonly Sprite Row, Banner, Band, Key, Meter, Fill, Activate, Completed, Time, Claim,
                Clock, Diamond, Star, Reached, Line, Shade, Spark;
            readonly System.Collections.Generic.Dictionary<string,Sprite> icons = new();

            public PassSkin()
            {
                var sheet = Resources.Load<Texture2D>("Flow/BattlePass/PassSkin");
                float scale = sheet.width / PassWidth;
                Sprite Cut(int x,int y,int w,int h)
                {
                    var rect = new Rect(x*scale,sheet.height-(y+h)*scale,w*scale,h*scale);
                    return Sprite.Create(sheet,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
                }
                Row = Cut(0,0,736,242);
                Banner = Cut(0,250,736,104);
                Band = Cut(0,360,736,160);
                Key = Cut(0,530,80,130);
                Meter = Cut(88,530,284,76);
                Fill = Cut(90,612,272,46);
                Activate = Cut(380,530,222,120);
                Completed = Cut(610,530,48,206);
                Time = Cut(0,668,180,56);
                Claim = Cut(188,665,160,64);
                Clock = Cut(354,665,54,54);
                Diamond = Cut(0,740,100,100);
                Star = Cut(108,740,100,100);
                Line = Cut(428,703,148,11);
                Reached = Cut(405,740,100,100);
                Shade = Cut(506,760,218,76);
                Spark = Cut(670,670,58,62);
            }

            public Sprite Icon(string name)
            {
                if (!icons.TryGetValue(name,out var icon))
                    icons[name] = icon = LoadFlowSprite("BattlePass/" + name);
                return icon;
            }
        }

        Image PassPicture(Transform parent,string name,Sprite art,float x,float y,float w,float h,bool fit=false)
        {
            var image = AddImage(parent,name,Color.white,false);
            image.sprite = art;
            image.preserveAspect = fit;
            PassBox(image.rectTransform,x,y,w,h);
            return image;
        }

        Text PassLabel(PassSkin skin,Transform parent,string value,float x,float y,float w,float h,int size,
            string edge="342048",float thickness=2)
        {
            var text = AddText(parent,"Season label",value,size,FontStyle.Normal,FromHex("FFF9D5"),TextAnchor.MiddleCenter);
            text.font = skin.Font;
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = size;
            text.resizeTextMinSize = 10;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            PassBox(text.rectTransform,x,y,w,h);
            var stroke = text.gameObject.AddComponent<Outline>();
            stroke.effectColor = FromHex(edge);
            stroke.effectDistance = new Vector2(thickness,-thickness);
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = FromHex(edge);
            shadow.effectDistance = new Vector2(0,-thickness);
            return text;
        }

        void PassTap(Image image,Action tap)
        {
            var button = AddPressButton(image,tap);
            button.transition = Selectable.Transition.None;
        }

        // The insert fits the 204 px recess of the 268 x 276 wooden menu button.
        // Draw the dot and rounded stem together so the i stays centered at any UI scale.
        static Sprite BuildPassInfoFace()
        {
            const int size = 204;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,true)
                { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size*size];
            Color top = FromHex("46D6FF"), bottom = FromHex("0063DB"), edge = FromHex("073883");
            Color ivory = FromHex("FFFBF1"), shade = FromHex("00529F");
            for (int y=0; y<size; y++)
            for (int x=0; x<size; x++)
            {
                float u=x-101.5f, v=y-101.5f;
                float r = new Vector2(u,v).magnitude;
                float bevel = new Vector2(u,v-8).magnitude;
                var color = Color.Lerp(bottom,top,(v+85)/170f);
                color = Color.Lerp(color,shade,Mathf.InverseLerp(86,94,bevel)*.56f);
                color = Color.Lerp(color,edge,Mathf.InverseLerp(94,101,r));
                if (u < 0 && v > 0 && ((u > -78 && u < -49) || (u > -43 && u < -34)))
                    color = Color.Lerp(color,Color.white,.6f*Mathf.InverseLerp(4,1,Mathf.Abs(r-87)));

                float Glyph(float h)
                {
                    float dot = new Vector2(u,h-50).magnitude-17;
                    var stem = new Vector2(Mathf.Max(0,Mathf.Abs(u)-5),Mathf.Max(0,Mathf.Abs(h+19)-27));
                    return Mathf.Min(dot,stem.magnitude-11);
                }
                float d = Glyph(v);
                color = Color.Lerp(color,edge,.65f*Mathf.InverseLerp(14,0,Glyph(v+9)));
                color = Color.Lerp(color,shade,Mathf.InverseLerp(4,2,Glyph(v+4)));
                color = Color.Lerp(color,ivory,Mathf.InverseLerp(1,-1,d));
                color.a = Mathf.Clamp01(102-r);
                pixels[y*size+x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }

        void BuildPass()
        {
            var skin = new PassSkin();
            var screen = NewRect("Battle Pass screen",contentArea);
            Stretch(screen);
            passCanvas = screen.gameObject.AddComponent<CanvasGroup>();
            passBackground = AddImage(root,"Pass backdrop",FromHex("48209A"),false);
            Stretch(passBackground.rectTransform);
            passBackground.transform.SetSiblingIndex(contentArea.GetSiblingIndex());
            passBackground.enabled = false;
            var body = NewRect("Slime Pass",screen);
            var viewport = NewRect("Reward viewport",body);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var list = NewRect("Reward tracks",viewport);
            int rows = FlowGame.Tiers.Length + 1;
            list.anchorMin = list.anchorMax = list.pivot = Vector2.up;
            list.sizeDelta = new Vector2(PassWidth,TierHeight*rows);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = list;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 55f;

            var forest = PassPicture(body,"Slime forest",skin.Icon("Forest"),0,0,PassWidth,410);
            var shadows = new Image[3];
            for (int i=0;i<shadows.Length;i++)
                shadows[i] = PassPicture(body,"Ground shadow",skin.Shade,0,0,0,0);
            var friends = PassPicture(body,"Slime trio",LoadFlowSprite("HomeSlimeTrio"),0,0,460,235,true);
            var leftChest = PassPicture(body,"Forest chest",skin.Icon("FreeChest"),0,0,130,128,true);
            var rightChest = PassPicture(body,"Royal chest",skin.Icon("PremiumChest"),0,0,130,128,true);
            PassPicture(leftChest.transform,"Glint",skin.Spark,0,22,37,39);
            PassPicture(rightChest.transform,"Glint",skin.Spark,92,2,42,44);
            PassPicture(forest.transform,"Sparkle",skin.Spark,155,61,29,31);
            PassPicture(forest.transform,"Sparkle",skin.Spark,177,48,13,14);
            PassPicture(forest.transform,"Sparkle",skin.Spark,551,82,36,38);
            PassPicture(forest.transform,"Sparkle",skin.Spark,573,96,18,19);
            const float cornerSize = 100, sideInset = 16, topInset = 12;
            var info = PassPicture(body,"Pass info",settingsIcon,sideInset,topInset,cornerSize,cornerSize,true);
            float unit = cornerSize / 276f;
            PassPicture(info.transform,"Info face",BuildPassInfoFace(),36*unit,24*unit,204*unit,204*unit);
            var close = PassPicture(body,"Close pass",closeIcon,PassWidth-sideInset-cornerSize,topInset,
                cornerSize,cornerSize,true);
            info.raycastPadding = close.raycastPadding = Vector4.one * -6f;
            PassTap(close,ShowHome);

            var bar = NewRect("Pass controls",body);
            var panel = PassPicture(bar,"Progress panel",skin.Band,0,16,736,160);
            PassPicture(bar,"Royal banner",skin.Banner,0,-70,736,104);
            PassLabel(skin,bar,"Slime Pass",176,-71,384,68,50,"862909",2);
            PassPicture(bar,"Season clock",skin.Time,277,-4,180,56);
            var clock = PassLabel(skin,bar,"",330,1,117,43,28,"660D1C",1.5f);
            var meter = NewRect("Key progress",bar);
            var socket = PassPicture(meter,"Meter",skin.Meter,0,0,284,76);
            var fill = PassPicture(meter,"Progress fill",skin.Fill,0,0,272,46);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            var key = PassPicture(meter,"Royal key",skin.Key,0,0,80,130);
            var marker = PassPicture(meter,"Next tier",skin.Diamond,0,0,100,100);
            var progress = PassLabel(skin,meter,"",0,0,180,52,36,"201547");
            var destination = PassLabel(skin,marker.transform,"",14,12,72,72,38,"283867");
            var activate = PassPicture(bar,"Activate",skin.Activate,439,52,222,114);
            PassLabel(skin,activate.transform,"Activate",12,3,198,76,45,"405F04",2.5f);
            // Keep coins in content-area coordinates, behind the help and chest popups.
            var rewardFlights = NewRect("Pass reward flights",screen);
            Stretch(rewardFlights);
            var preview = NewRect("Chest contents",screen);
            var dim = AddImage(preview,"Dismiss",new Color(.09f,.025f,.21f,.76f),false);
            Place(dim.rectTransform,-1,-1,2,2);
            void CloseChest() => preview.gameObject.SetActive(false);
            // The backdrop dismisses the preview without compressing the entire screen.
            dim.raycastTarget = true;
            var dismiss = dim.gameObject.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(() => { game.Audio.Play(FlowAudio.Cue.Tap); CloseChest(); });
            var chestBody = NewRect("Chest animation",preview);
            chestBody.sizeDelta = new Vector2(736,420);
            // Launch above the title, independent of the panel's entrance scale.
            var seasonCoins = NewRect("Season payout origin",preview);
            seasonCoins.anchoredPosition = Vector2.up * (chestBody.sizeDelta.y*.5f + 32f);
            RegisterPopup(preview,chestBody);
            AddToyPanel(chestBody,"Chest panel",.04f,.04f,.96f,.96f,FromHex("6337C4"),FromHex("FFCA26"));
            var previewTitle = PassLabel(skin,chestBody,"",84,38,568,79,43);
            var closePreview = PassPicture(chestBody,"Close chest",closeIcon,621,-5,94,94,true);
            closePreview.raycastPadding = close.raycastPadding;
            PassTap(closePreview,CloseChest);
            var contents = NewRect("Items",chestBody);
            PassBox(contents,63,118,610,175);
            var details = PassLabel(skin,chestBody,"",76,107,584,200,30,"291A71",1.2f);
            PassLabel(skin,chestBody,"Tap to close",119,310,498,68,26);
            preview.gameObject.SetActive(false);
            void Preview(string title,string message="")
            {
                DestroyChildren(contents);
                previewTitle.text = title;
                details.text = message;
                preview.gameObject.SetActive(true);
                PlayPopup(preview);
            }
            PassTap(info,()=>Preview("Food Pass",
                "Win levels from Lv 35 for Pass keys:\nNormal +1 • Hard +3 • Extreme +5.\nClaim free rewards on the left, Premium on the right.\nBonus Bank: 10 extra keys = 125 gold (max 5,000)."));
            var passGoldSlot = PopupGoldSlot(screen);
            float center = (passGoldSlot.anchorMin.x + passGoldSlot.anchorMax.x)*.5f;
            passGoldSlot.anchorMin += Vector2.right*(.5f-center);
            passGoldSlot.anchorMax += Vector2.right*(.5f-center);
            float showGoldUntil = 0;
            void AwardGold(RectTransform source,int amount,bool counted=false)
            {
                if (amount<=0) return;
                passGoldSlot.gameObject.SetActive(true);
                showGoldUntil = Time.unscaledTime + 2.5f;
                // Season payouts originate in the popup itself.
                FlyGold(source,amount,counted,layer: source == seasonCoins ? contentArea : rewardFlights);
            }

            Vector2 lastSize = Vector2.zero;
            Vector3 lastInsets = Vector3.zero;
            bool active = false;
            void Layout()
            {
                var size = contentArea.rect.size;
                var insets = new Vector3(contentArea.anchorMin.x*root.rect.width,
                    (1f-contentArea.anchorMax.y)*root.rect.height,(1f-contentArea.anchorMax.x)*root.rect.width);
                if (size.x <= 0 || size.y <= 0 || (lastSize == size && lastInsets == insets && active == game.Premium)) return;
                lastSize = size;
                lastInsets = insets;
                active = game.Premium;
                float scale = size.x / PassWidth;
                float height = size.y / scale;
                preview.localScale = body.localScale = Vector3.one * scale;
                preview.sizeDelta = body.sizeDelta = new Vector2(PassWidth,height);
                float horizon = Mathf.Clamp(height*.275f,224,420);
                float panelScale = Mathf.Clamp(height/1270f,.81f,1);
                float barBottom = horizon + (active ? 148 : 176)*panelScale;
                // Extend only the forest to the screen edges. Buttons stay inside the safe area.
                var extra = insets / scale;
                PassBox(forest.rectTransform,-extra.x,-extra.y,PassWidth+extra.x+extra.z,horizon+5+extra.y);
                float artHeight = Mathf.Min(222,(horizon-72)*.91f);
                float artWidth = 2.04f*artHeight;
                float floor = horizon-72;
                PassBox(friends.rectTransform,(736-artWidth)*.5f,floor-artHeight,artWidth,artHeight);
                PassBox(shadows[0].rectTransform,368-artWidth*.56f,floor-40,artWidth*1.12f,55);
                float chestSize = Mathf.Min(139,artHeight*.67f);
                float inset = Mathf.Max(20,(736-artWidth)*.5f-chestSize+15);
                for (int side=0;side<2;side++)
                {
                    float x = side==0 ? inset : 736-inset-chestSize;
                    PassBox((side==0 ? leftChest : rightChest).rectTransform,x,floor+24-chestSize,chestSize,chestSize);
                    PassBox(shadows[side+1].rectTransform,x-14,floor-11,chestSize+28,44);
                }
                PassBox(bar,0,horizon,736,176);
                bar.pivot = Vector2.up;
                bar.anchoredPosition = Vector2.down*horizon;
                bar.localScale = new Vector3(1,panelScale,1);
                activate.gameObject.SetActive(!active);
                PassBox(panel.rectTransform,0,16,736,active ? 132 : 160);
                PassBox(meter,active ? 100 : 18,active ? 27 : 44,active ? 552 : 365,130);
                meter.localScale = new Vector3(1,active ? .90f : 1,1);
                float span = active ? 458 : 264;
                PassBox(socket.rectTransform,36,26,span,76);
                PassBox(fill.rectTransform,43,41,span-14,46);
                PassBox(progress.rectTransform,69,30,span-73,63);
                PassBox(key.rectTransform,4,0,87,130);
                PassBox(marker.rectTransform,span-6,14,100,100);
                PassBox(viewport,0,barBottom,PassWidth,height-barBottom);
                list.anchoredPosition = Vector2.up*Mathf.Clamp(list.anchoredPosition.y,0,Mathf.Max(0,list.rect.height-viewport.rect.height));
            }

            string Icon(int type) => type switch
            {
                1 => "Coin", 3 => "Infinite", 8 => "Slot", 9 => "Pick",
                10 => "Ufo", 11 => "Blaster", 17 => "Speed", 18 => "MaxLife",
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
            void ShowChest(int index,bool paid,FlowGame.Prize[] items)
            {
                Preview((paid ? "Premium" : "Free") + "  •  Stage " + index);
                float width = contents.rect.width/items.Length;
                for (int j=0;j<items.Length;j++)
                {
                    PassPicture(contents,"Reward",skin.Icon(Icon(items[j].Type)),width*j+4,0,width-8,112,true);
                    PassLabel(skin,contents,items[j].ToString(),width*j+2,115,width-4,66,24,"34135D",1);
                }
            }

            var markers = new Image[rows];
            var rails = new Image[rows];
            var lines = new Image[rows];
            var locks = new Image[rows,2];
            var claims = new Image[rows,2];
            var rewards = new RectTransform[rows,2];
            Image bankLock = null, bankClaim = null;
            FlowSpinMesh bankSpine = null;
            void UpdateClock()
            {
                var time = TimeSpan.FromSeconds(game.Remaining);
                clock.text = time.Days>0 ? $"{time.Days}d {time.Hours}h" :
                    time.Hours>0 ? $"{time.Hours}h {time.Minutes}m" : $"{time.Minutes}m {time.Seconds}s";
            }
            void Draw()
            {
                Layout();
                UpdateClock();
                RefreshGold();
                progress.text = game.Progress;
                fill.fillAmount = game.PassFill;
                destination.text = game.Stage == rows-2 ? "Bank" : (game.Stage+1).ToString();
                // Keep the progress currency logic, but show a slime drop in the theme.
                key.sprite = game.Stage == rows-2 ? skin.Icon("Coin") : LoadFlowSprite("SlimeDrop");
                key.preserveAspect = true;
                for (int i=0; i<rows-1; i++)
                {
                    bool unlocked = i <= game.Stage;
                    rails[i].enabled = unlocked;
                    lines[i].enabled = i <= game.Stage+1;
                    markers[i].sprite = i == 0 ? skin.Star : unlocked ? skin.Reached : skin.Diamond;
                    for (int side=0; side<2; side++)
                    {
                        bool paid = side==1;
                        bool taken = game.Taken(i,paid);
                        bool ready = !taken && unlocked && (!paid || game.Premium);
                        var state = locks[i,side];
                        state.sprite = skin.Icon(taken ? "Check" : "Lock");
                        state.gameObject.SetActive(taken || (paid && !game.Premium));
                        claims[i,side].gameObject.SetActive(ready);
                        // Center the entire reward in the usable face above the Claim button.
                        var reward = rewards[i,side];
                        reward.anchoredPosition = new Vector2(94,ready ? -76 : -87);
                        reward.localScale = Vector3.one * (ready ? .86f : 1f);
                    }
                }
                if (bankClaim != null) bankClaim.gameObject.SetActive(game.CanClaimBonusBank);
                if (bankLock != null)
                {
                    bankLock.sprite = skin.Icon(game.BonusBankClaimed ? "Check" : "Lock");
                    bankLock.gameObject.SetActive(game.BonusBankClaimed || !game.Premium);
                }
            }
            PassTap(activate,() =>
            {
                if (game.Premium) return;
                if (!game.TestMode) { Preview("Slime Pass","Premium purchases are currently unavailable."); return; }
                game.TestPremium();
                Draw();
            });

            for (int row=0; row<rows; row++)
            {
                int index = row;
                var strip = PassPicture(list,"Stage "+row,skin.Row,0,row*TierHeight,PassWidth,TierHeight).rectTransform;
                bool bank = row == rows-1;
                if (!bank)
                {
                    rails[row] = PassPicture(strip,"Reached",skin.Completed,344,16,48,206);
                    lines[row] = PassPicture(strip,"Gold divider",skin.Line,0,233,736,10);
                }
                var point = markers[row] = PassPicture(strip,"Tier",skin.Diamond,321,73,94,94);
                if(row>0) PassLabel(skin,point.transform,bank ? "Bank" : row.ToString(),11,12,72,67,36,"233765");
                for (int side=0; side<2; side++)
                {
                    bool paid = side==1;
                    float x = paid ? 555 : 181;
                    var card = NewRect(paid ? "Premium" : "Free",strip);
                    PassBox(card,x-94,30,188,180);
                    var reward = rewards[row,side] = NewRect("Reward",card);
                    PassBox(reward,0,13,188,148);
                    if (bank)
                    {
                        var bankSlotSprite = EventSprite("PassBonusBankSlot");
                        if (paid && bankSlotSprite != null)
                            PassPicture(card, "BankSlotBg", bankSlotSprite, 8, 98, 172, 50);
                        Image bankArt;
                        if (paid && Resources.Load<TextAsset>("Flow/Events/PassBonusIdle") != null)
                        {
                            var bankFxRect = NewRect("BonusBankSpine", reward);
                            PassBox(bankFxRect, 14, -8, 160, 124);
                            bankSpine = bankFxRect.gameObject.AddComponent<FlowSpinMesh>();
                            bankSpine.Clip("Flow/Events/PassBonus", "Idle", 420f);
                            bankArt = AddImage(bankFxRect, "Bonus Bank", Color.clear, false);
                            Stretch(bankArt.rectTransform);
                            bankArt.raycastTarget = true;
                        }
                        else
                        {
                            bankArt = PassPicture(reward,"Bonus Bank",skin.Icon(paid ? "Bank" : "Coin"),29,0,130,108,true);
                        }
                        PassLabel(skin,reward,paid ? "Bonus Bank" : "10 keys = 125 gold",12,105,164,44,25);
                        PassTap(bankArt,()=>Preview("Bonus Bank",
                            $"10 extra keys = 125 gold (max 5,000)\nPremium players can claim once full or at season end.\n{game.Bank} / {FlowGame.BankCap} gold saved"));
                        if (paid)
                        {
                            bankLock = PassPicture(card, "Bank Status", skin.Icon("Lock"), 151, 126, 61, 69, true);
                            bankClaim = PassPicture(card, "Claim Bank", skin.Claim, 14, 143, 160, 64);
                            PassLabel(skin, bankClaim.transform, "Claim", 7, 0, 146, 54, 35, "355400");
                            PassTap(bankClaim, () =>
                            {
                                int before = game.Gold;
                                if (!game.TryClaimBonusBank()) return;
                                bankSpine?.Clip("Flow/Events/PassBonus", "End", 420f, false, "Idle");
                                game.Audio.EventSound("ui_ShowReward");
                                AwardGold(bankArt.rectTransform, game.Gold - before);
                                Draw();
                            });
                        }
                        continue;
                    }
                    var tier = FlowGame.Tiers[row];
                    var items = paid ? tier.Premium : tier.Free;
                    bool bundle = items.Length > 1;
                    var item = items[0];
                    string art = bundle ? (paid ? "PremiumChest" : "FreeChest") : Icon(item.Type);
                    bool timed = !bundle && (item.Type==3 || item.Type==17);
                    bool iconOnly = !bundle && item.Type==18;
                    var icon = PassPicture(reward,art,skin.Icon(art),29,iconOnly ? 12 : 0,130,iconOnly ? 124 : 108,true);
                    if (bundle)
                    {
                        PassTap(icon,()=>ShowChest(index,paid,items));
                        PassLabel(skin,reward,items.Length+" items",12,105,164,44,29);
                    }
                    else if (timed)
                    {
                        PassPicture(reward,"Duration",skin.Clock,35,105,44,44);
                        PassLabel(skin,reward,item.Amount+"m",79,103,74,46,35,"173250",1.7f);
                    }
                    else if (!iconOnly)
                    {
                        PassLabel(skin,reward,item.Type==1 ? item.Amount.ToString() : "x"+item.Amount,
                            12,102,164,48,37,"19375A",2);
                    }
                    locks[row,side] = PassPicture(card,"Status",skin.Icon("Lock"),151,126,61,69,true);
                    var claim = claims[row,side] = PassPicture(card,"Claim",skin.Claim,14,143,160,64);
                    PassLabel(skin,claim.transform,"Claim",7,0,146,54,35,"355400");
                    PassTap(claim,() =>
                    {
                        int before = game.Gold;
                        if (!game.Claim(index,paid)) return;
                        AwardGold(icon.rectTransform,game.Gold-before);
                        game.RefreshHeartDisplay(true);
                        Draw();
                    });
                }
            }

            long last = -1;
            openPass = () =>
            {
                if (!game.PassUnlocked) return;
                game.RefreshSeason();
                int target = game.FirstClaimableStage();
                if (target < 0) target = game.Stage;
                int payout = game.TakeSeasonSummary(out int receivedGold);
                bool alreadyShown = displayedGold + pendingGold == game.Gold;
                preview.gameObject.SetActive(false);
                last = game.Remaining;
                if (visibleScreen != passCanvas)
                {
                    CloseFeatures();
                    homeGold.transform.parent.SetParent(passGoldSlot,false);
                    SwitchScreen(passCanvas);
                }
                Draw();
                scroll.StopMovement();
                list.anchoredPosition = Vector2.up*Mathf.Min(target*TierHeight,
                    Mathf.Max(0,list.rect.height-viewport.rect.height));
                if (payout >= 0)
                {
                    Preview("Season ended","Unclaimed rewards collected.\nBonus Bank  +" + payout + " gold");
                    AwardGold(seasonCoins,receivedGold,alreadyShown);
                }
                else if (!game.PassTutorialSeen)
                {
                    game.MarkPassTutorialSeen();
                    Preview("Food Pass",
                        "Win levels from Lv 35 for Pass keys!\nNormal +1 • Hard +3 • Extreme +5\n30 stages & Bonus Bank\n(10 keys = 125 gold, max 5,000)");
                }
            };
            tickPass = () =>
            {
                if (visibleScreen != passCanvas) return;
                Layout();
                bool showGold = pendingGold>0 || Time.unscaledTime<showGoldUntil;
                if (passGoldSlot.gameObject.activeSelf != showGold) passGoldSlot.gameObject.SetActive(showGold);
                if (last == game.Remaining) return;
                last = game.Remaining;
                if (last == 0 || game.HasSeasonSummary) openPass();
                else UpdateClock();
            };
            screen.gameObject.SetActive(false);
        }
    }
}
