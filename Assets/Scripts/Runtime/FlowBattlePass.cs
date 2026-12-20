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
                3 => "Infinite hearts " + Amount + "m",
                17 => "Speed 2× " + Amount + "m",
                18 => "Max hearts +3",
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

        // Flow tuning. The reference stores stage costs independently of season settings.
        const int SeasonDays = 30, ApplesPerWin = 3, BankStep = 5, BankCoins = 100, BankCap = 5000;
        const string PassKey = "FLow.Pass.v1";
        [Serializable]
        sealed class Season
        {
            public long end;
            public int stage, apples, freeMask, premiumMask;
            public bool premium;
        }

        Season season;
        long infiniteUntil;
        internal int HeartLimit => MaxHearts + (PassUnlocked && season != null && (season.premiumMask & 1) != 0 ? 3 : 0);
        internal long InfiniteSeconds => Math.Max(0, infiniteUntil - UtcSeconds);
        internal int Stage => season?.stage ?? 0;
        internal bool Premium => PassUnlocked && season != null && season.premium;
        internal long Remaining => PassUnlocked && season != null ? Math.Max(0, season.end - UtcSeconds) : 0;
        internal int Bank => Stage == Tiers.Length - 1 ? Math.Min(BankCap, season.apples / BankStep * BankCoins) : 0;
        internal float PassFill => !PassUnlocked ? 0f : Stage == Tiers.Length - 1 ? (float)Bank / BankCap : (float)season.apples / Tiers[Stage + 1].Cost;
        internal string Progress => !PassUnlocked ? "" : Stage == Tiers.Length - 1
            ? "Bonus Bank   " + Bank + " / " + BankCap + " gold"
            : "Stage " + Stage + " / 30     Apples " + season.apples + " / " + Tiers[Stage + 1].Cost;

        void SavePass() => PlayerPrefs.SetString(PassKey, JsonUtility.ToJson(season));
        void LoadPass()
        {
            long.TryParse(PlayerPrefs.GetString(PassKey + ".Life"), out infiniteUntil);
            string json = PlayerPrefs.GetString(PassKey);
            season = string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<Season>(json);
            RefreshSeason();
        }

        internal void RefreshSeason()
        {
            if (!PassUnlocked) return;
            if (season != null && Remaining > 0) return;
            if (season != null)
            {
                int before = gold;
                int payout = Premium ? Bank : 0;
                for (int i = 0; i <= Stage; i++)
                {
                    GrantTrack(i, false);
                    GrantTrack(i, true);
                }
                if (payout > 0) AddPassGold(payout);
                PlayerPrefs.SetInt(PassKey + ".Summary", payout + 1);
                PlayerPrefs.SetInt(PassKey + ".SummaryGold", gold - before);
            }
            season = new Season { end = UtcSeconds + SeasonDays * 86400L };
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

        void AdvancePass()
        {
            RefreshSeason();
            season.apples += ApplesPerWin;
            while (Stage + 1 < Tiers.Length && season.apples >= Tiers[Stage + 1].Cost)
            {
                season.stage++;
                season.apples -= Tiers[Stage].Cost;
            }
            season.apples = Math.Min(season.apples, BankCap / BankCoins * BankStep);
            SavePass();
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

        internal void TestPremium()
        {
            if (!TestMode || Remaining == 0) return;
            season.premium = true;
            SavePass();
            PlayerPrefs.Save();
        }

        void AddPassGold(int amount) => SetGold((int)Math.Min(int.MaxValue, (long)gold + amount));

        bool GrantTrack(int index, bool paid)
        {
            if (index < 0 || index > Stage || (paid && !Premium) || Taken(index, paid)) return false;
            if (paid) season.premiumMask |= 1 << index;
            else season.freeMask |= 1 << index;
            foreach (var item in paid ? Tiers[index].Premium : Tiers[index].Free)
            {
                int amount = item.Amount;
                switch (item.Type)
                {
                    case 1: AddPassGold(amount); break;
                    case 3:
                        infiniteUntil = Math.Max(infiniteUntil, UtcSeconds) + amount * 60;
                        PlayerPrefs.SetString(PassKey + ".Life", infiniteUntil.ToString());
                        break;
                    case 17: GrantDoubleSpeed(amount); break;
                    case 18: break; // HeartLimit reads the premium stage-zero flag.
                    default:
                        var kind = (BoosterKind)(item.Type - 8);
                        PlayerPrefs.SetInt(BoosterUsesKey(kind), (int)Math.Min(int.MaxValue, (long)BoosterUses(kind) + amount));
                        break;
                }
            }
            return true;
        }
    }
    public sealed partial class FlowUI
    {
        Action openPass;
        Action tickPass;
        CanvasGroup passCanvas;
        Image passBackground;

        void BuildPass()
        {
            var screen = NewRect("Battle Pass screen", contentArea);
            Stretch(screen);
            passCanvas = screen.gameObject.AddComponent<CanvasGroup>();
            var body = NewRect("Food Pass", screen);
            Place(body, 0f, 0f, 1f, .9f);
            var sprites = new System.Collections.Generic.Dictionary<string, Sprite>();
            Sprite Art(string key)
            {
                if (sprites.TryGetValue(key, out var sprite)) return sprite;
                var texture = Resources.Load<Texture2D>("Flow/BattlePass/" + key);
                sprite = Sprite.Create(texture, new Rect(0,0,texture.width,texture.height),
                    Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
                sprites.Add(key, sprite);
                return sprite;
            }
            Image Pic(Transform parent, string key, float x, float y, float r, float t, bool preserve = false)
            {
                var image = AddImage(parent,key,Color.white,false);
                image.sprite = Art(key);
                image.preserveAspect = preserve;
                Place(image.rectTransform,x,y,r,t);
                return image;
            }
            Button Tap(Image image, Action action)
            {
                image.raycastTarget = true;
                var button = image.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.onClick.AddListener(() => { game.Audio.Play(FlowAudio.Cue.Tap); action(); });
                return button;
            }
            Text Label(Transform parent,string value,float x,float y,float r,float t,int size,bool light = true)
            {
                var text = AddText(parent,"Season label",value,size,FontStyle.Bold,
                    light ? Color.white : FromHex("572A16"),TextAnchor.MiddleCenter);
                text.resizeTextForBestFit = true;
                text.resizeTextMaxSize = size;
                text.resizeTextMinSize = 8;
                Place(text.rectTransform,x,y,r,t);
                if (light)
                {
                    var edge = text.gameObject.AddComponent<Outline>();
                    edge.effectColor = FromHex("492210");
                    edge.effectDistance = new Vector2(1.4f,-1.4f);
                }
                return text;
            }
            passBackground = Pic(root, "Forest", 0, 0, 1, 1);
            passBackground.transform.SetSiblingIndex(contentArea.GetSiblingIndex());
            var backgroundFit = passBackground.gameObject.AddComponent<AspectRatioFitter>();
            backgroundFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            backgroundFit.aspectRatio = passBackground.sprite.rect.width / passBackground.sprite.rect.height;
            passBackground.enabled = false;
            Pic(body,"FreeLane",0,0,.5f,1);
            Pic(body,"PremiumLane",.5f,0,1,1);
            Pic(body,"Forest",0,.78f,1,1f/.9f);
            var passGoldSlot = PopupGoldSlot(screen);
            AddBackButton(screen, ShowHome);
            Pic(body,"Treasure",0,.78f,1,.868f);
            Pic(body,"LeftLeaves",0,.84f,.19f,1f/.9f);
            Pic(body,"RightLeaves",.81f,.84f,1,1f/.9f);
            Pic(body,"Title",.19f,.918f,.81f,.993f,true);
            Pic(body,"Timer",.30f,.866f,.70f,.916f);
            Pic(body,"Clock",.269f,.863f,.369f,.92f,true);
            var clock = Label(body,"",.36f,.867f,.675f,.914f,18);
            Pic(body,"Bar",0,.768f,1,.856f);
            Pic(body,"Progress",.18f,.797f,.82f,.845f);
            var fill = Pic(body,"Fill",.19f,.801f,.81f,.841f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Pic(body,"Apple",.096f,.781f,.25f,.862f,true);
            var progress = Label(body,"",.24f,.797f,.797f,.846f,18);
            Pic(body,"Free",.035f,.724f,.426f,.795f);
            Pic(body,"Premium",.574f,.724f,.965f,.795f);
            int rows = FlowGame.Tiers.Length + 1;
            const float visibleRows = 3f;
            var viewport = NewRect("Reward viewport", body);
            Place(viewport, 0f, .156f, 1f, .721f);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var list = NewRect("Reward tracks", viewport);
            Place(list, 0f, 1f - rows / visibleRows, 1f, 1f);
            list.pivot = new Vector2(.5f, 1f);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = list;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 55f;
            Pic(list,"Track",.479f,.5f/rows,.521f,1f-.5f/rows);
            var markers = new Image[rows];
            var locks = new Image[rows,2];
            var claims = new Image[rows,2];
            var captions = new Text[rows,2];
            Pic(body,"Bar",0,0,1,.153f);
            Pic(body,"GoldLine",0,.149f,1,.156f);
            var hint = Label(body,"",.025f,.103f,.975f,.147f,16);
            var activate = Pic(body,"Activate",.24f,.003f,.76f,.101f);
            var actionText = Label(activate.transform,"",.055f,.21f,.945f,.94f,19);
            var safe = Pic(body,"Safe",.80f,.012f,.96f,.098f,true);

            var preview = NewRect("Chest contents",screen);
            Place(preview, 0, 0, 1, .9f);
            passGoldSlot.SetAsLastSibling();
            var shade = AddImage(preview,"Dismiss",new Color(0,0,0,.72f),false);
            Place(shade.rectTransform, 0, 0, 1, 1f/.9f);
            void CloseChest() => preview.gameObject.SetActive(false);
            Tap(shade, CloseChest);
            var chestBody = NewRect("Chest animation", preview);
            Stretch(chestBody);
            RegisterPopup(preview, chestBody);
            AddToyPanel(preview, "Chest panel", .05f, .33f, .95f, .67f, FromHex("007E8B"), FromHex("FFC934"));
            var previewTitle = Label(preview,"",.14f,.572f,.86f,.647f,24);
            AddIconButton(preview, "Close chest", closeIcon, .86f, .587f, .985f, .69f, CloseChest);
            var contents = NewRect("Items",preview);
            Place(contents,.075f,.393f,.925f,.565f);
            Label(preview,"Tap to close",.1f,.35f,.9f,.406f,16);
            while (preview.childCount > 2) preview.GetChild(2).SetParent(chestBody, false);
            preview.gameObject.SetActive(false);

            string Icon(int type) => type switch
            {
                1 => "Coin", 3 => "Infinite", 8 => "Slot", 9 => "Pick",
                10 => "Ufo", 11 => "Blaster", 17 => "Speed", 18 => "MaxLife",
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
            void ShowChest(int index, bool paid, FlowGame.Prize[] items)
            {
                DestroyChildren(contents);
                previewTitle.text = (paid ? "Premium" : "Free") + "  •  Stage " + index;
                float width = 1f / items.Length;
                for (int j=0;j<items.Length;j++)
                {
                    float x = j * width;
                    Pic(contents,Icon(items[j].Type),x,.36f,x+width,.99f,true);
                    Label(contents,items[j].ToString(),x,0,x+width,.36f,16);
                }
                preview.gameObject.SetActive(true);
                PlayPopup(preview);
            }
            void UpdateClock()
            {
                var time = TimeSpan.FromSeconds(game.Remaining);
                clock.text = $"{time.Days}d {time:hh\\:mm\\:ss}";
            }

            void Draw()
            {
                UpdateClock();
                RefreshGold();
                progress.text = game.Progress;
                fill.fillAmount = game.PassFill;
                actionText.text = game.Premium ? "Premium active" : "Premium unavailable";
                if (game.TestMode && !game.Premium) actionText.text = "Activate Premium (TEST)";
                for (int i=0; i<rows-1; i++)
                {
                    markers[i].sprite = Art(i < game.Stage ? "Done" : i == game.Stage ? "Stage" : "Future");
                    for (int side=0; side<2; side++)
                    {
                        bool taken = game.Taken(i, side==1);
                        bool ready = !taken && i <= game.Stage && (side==0 || game.Premium);
                        locks[i,side].sprite = Art(taken ? "Check" : "Lock");
                        locks[i,side].gameObject.SetActive(!ready);
                        claims[i,side].gameObject.SetActive(ready);
                        captions[i,side].text = taken ? "Claimed" : ready ? "" :
                            i > game.Stage ? FlowGame.Tiers[i].Cost+" apples" : "Premium only";
                    }
                }
                captions[rows-1,1].text = game.Bank + " gold at season end";
            }
            Tap(activate,() =>
            {
                if (game.Premium) return;
                if (game.TestMode)
                {
                    game.TestPremium();
                    Draw();
                }
                else hint.text = "Premium purchases unavailable";
            });

            for (int row=0; row<rows; row++)
            {
                float top = 1f - (row + .035f) / rows;
                var strip = NewRect("Stage " + row,list);
                Place(strip,0,top-.92f/rows,1,top);
                markers[row] = Pic(strip,"Stage",.415f,.265f,.585f,.735f,true);
                bool bank = row == rows-1;
                Label(strip,bank ? "BANK" : row.ToString(),.435f,.34f,.565f,.69f,bank ? 14 : 25);
                for (int side=0; side<2; side++)
                {
                    int index = row;
                    bool paid = side==1;
                    float x = paid ? .62f : .065f;
                    var card = Pic(strip,paid ? "PremiumCard" : "FreeCard",x,0,x+.315f,1).rectTransform;
                    captions[row,side] = Label(card,"",.065f,.105f,.935f,.275f,15,false);
                    if (bank)
                    {
                        Pic(card,paid ? "Bank" : "Coin",.15f,.285f,.85f,.9f,true);
                        if (!paid) captions[row,side].text = "5 apples = 100 gold";
                        continue;
                    }
                    var tier = FlowGame.Tiers[row];
                    var items = paid ? tier.Premium : tier.Free;
                    bool bundle = items.Length > 1;
                    string key = bundle ? (paid ? "PremiumChest" : "FreeChest") : Icon(items[0].Type);
                    var icon = Pic(card,key,.16f,.405f,.84f,.955f,true);
                    Label(card,bundle ? "View " + items.Length + " items" : items[0].ToString(),
                        .07f,.27f,.93f,.415f,16,false);
                    if (bundle) Tap(icon,()=>ShowChest(index,paid,items));
                    locks[row,side] = Pic(card,"Lock",.733f,.713f,1.015f,1.045f,true);
                    var claim = claims[row,side] = Pic(card,"Claim",.117f,.005f,.883f,.26f);
                    Label(claim.transform,"CLAIM",.08f,.14f,.92f,.96f,17);
                    Tap(claim,() =>
                    {
                        int before = game.Gold;
                        if (!game.Claim(index,paid)) return;
                        FlyGold(icon.rectTransform, game.Gold - before);
                        hint.text = "Stage " + index + (paid ? " premium" : " free") + " rewards received!";
                        game.RefreshHeartDisplay(true);
                        Draw();
                    });
                }
            }
            openPass = () =>
            {
                if (!game.PassUnlocked) return;
                game.RefreshSeason();
                int target = game.FirstClaimableStage();
                if (target < 0) target = game.Stage;
                int payout = game.TakeSeasonSummary(out int receivedGold);
                bool alreadyShown = displayedGold + pendingGold == game.Gold;
                hint.text = payout >= 0 ? "Season ended. Rewards credited • Bank +" + payout
                    : "Win for +3 apples   •   Scroll for more rewards";
                preview.gameObject.SetActive(false);
                if (visibleScreen != passCanvas)
                {
                    CloseFeatures();
                    homeGold.transform.parent.SetParent(passGoldSlot, false);
                    SwitchScreen(passCanvas);
                }
                Draw();
                scroll.StopMovement();
                scroll.verticalNormalizedPosition = 1f - Mathf.Clamp01(target / (rows - visibleRows));
                if (payout >= 0) FlyGold(safe.rectTransform, receivedGold, alreadyShown);
            };
            long last = -1;
            tickPass = () =>
            {
                if (visibleScreen != passCanvas || last == game.Remaining) return;
                last = game.Remaining;
                if (last == 0 || game.HasSeasonSummary) openPass();
                else UpdateClock();
            };
            screen.gameObject.SetActive(false);
        }
    }
}



