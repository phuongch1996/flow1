using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowGame
    {
        private const string RankKey = "FLow.Rank.Cleared";
        private const string MonthlyScoreKey = "FLow.MonthlyLeaderboard.Score";
        private const string MonthlyKey = "FLow.MonthlyLeaderboard.Month";
        internal int RankedLevel { get; private set; }
        internal int MonthlyScore { get; private set; }
        internal int MonthlyWins { get; private set; }
        internal string MonthlySeason { get; private set; }

        private void InitializeRank()
        {
            // Old saves have no separate record of consecutive campaign clears.
            RankedLevel = Mathf.Clamp(PlayerPrefs.GetInt(RankKey, highestLevel - 1), 0, FlowLevelRepository.MaxLevel);
            PlayerPrefs.SetInt(RankKey, RankedLevel);
            PlayerPrefs.Save();
            RefreshMonthlyLeaderboard();
        }

        private void RecordRankWin()
        {
            if (levelNumber != RankedLevel + 1) return;
            RankedLevel = levelNumber;
            PlayerPrefs.SetInt(RankKey, RankedLevel);
        }

        private void RefreshMonthlyLeaderboard()
        {
            string month = DateTime.UtcNow.ToString("yyyy-MM");
            MonthlySeason = PlayerPrefs.GetString(MonthlyKey, month);
            if (MonthlySeason != month)
            {
                MonthlySeason = month;
                PlayerPrefs.SetString(MonthlyKey, month);
                PlayerPrefs.SetInt(MonthlyScoreKey, 0);
                PlayerPrefs.Save();
            }
            MonthlyScore = Mathf.Max(0, PlayerPrefs.GetInt(MonthlyScoreKey, 0));
            MonthlyWins = MonthlyScore / 100;
        }

        private void RecordMonthlyWin()
        {
            RefreshMonthlyLeaderboard();
            // Food Hunt's monthly board rewards completed levels. Keep the score
            // deterministic offline so it can later be replaced by server sync.
            MonthlyScore += 100;
            MonthlyWins++;
            PlayerPrefs.SetInt(MonthlyScoreKey, MonthlyScore);
        }
    }

    public sealed partial class FlowUI
    {
        private const int VisibleRows = 9;
        private Sprite[] rankSkins;
        private readonly List<(string name, int score, bool self)> ranks = new List<(string, int, bool)>();
        private readonly List<Action<int>> rankCells = new List<Action<int>>();
        private RectTransform rankArea, rankList;
        private ScrollRect rankScroll;
        private Action<int> currentPlayerRow;
        private Text rankSeason;
        private Text rankSummary;
        private RectTransform pinnedRank;
        private int playerIndex;
        private Action<bool> showRankDetails;

        private void BuildRank()
        {
            var overlay = NewRect("Rank overlay", contentArea);
            Stretch(overlay);
            var dim = AddImage(overlay, "Backdrop", new Color(.12f,.08f,.06f,.67f), false);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            rankArea = NewRect("Rank area", overlay);
            Place(rankArea, .025f,.02f,.975f,.98f);
            var frame = NewRect("Leaderboard",rankArea);
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 492f / 846f;
            rankSkins = new[] {
                RankSurface("FFF473","FFA42A"), RankSurface("E2F7FF","8DB1E3"),
                RankSurface("FFD198","E58C4A"), RankSurface("FFF9EE","EFDCC5"),
                RankSurface("B4F30B","53B600")
            };
            AddImageBox(frame,"Rim",0,0,1,1,FromHex("122F65"));
            AddImageBox(frame,"Panel",.008f,.008f,.992f,.99f,FromHex("2B5595"));
            var header = AddImage(frame,"Header",Color.white,false);
            header.sprite = RankSurface("A1C1F0","4F80C7",480,90,19);
            Place(header.rectTransform,.008f,.88f,.992f,.996f);
            AddImageBox(frame,"Gold trim",.13f,.983f,.87f,.993f,FromHex("FFBD16"));
            var title = ProfileText(frame,"Title","Leaderbroad",.148f,.888f,.852f,.982f,42);
            title.color = FromHex("FFDE39");
            var stroke = title.gameObject.AddComponent<Outline>();
            stroke.effectColor = FromHex("9A4113");
            stroke.effectDistance = new Vector2(2,-2);
            AddIconButton(frame,"Close rank",closeIcon,.854f,.875f,1,.997f,CloseFeatures);

            var board = NewRect("Monthly standings",frame);
            Place(board,.056f,.022f,.944f,.867f);
            var viewport = AddImage(board,"Rank viewport",Color.clear,false);
            Place(viewport.rectTransform,0,.102f,1,1);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            rankList = NewRect("Rank rows",viewport.transform);
            rankList.pivot = Vector2.up;
            rankScroll = viewport.gameObject.AddComponent<ScrollRect>();
            rankScroll.viewport = viewport.rectTransform;
            rankScroll.content = rankList;
            rankScroll.horizontal = false;
            rankScroll.movementType = ScrollRect.MovementType.Clamped;
            rankScroll.scrollSensitivity = 45;
            pinnedRank = NewRect("Current player",board);
            Place(pinnedRank,0,0,1,.096f);
            currentPlayerRow = BuildRankCell(pinnedRank);
            rankSummary = ProfileText(board,"Your wins","",0,0,1,.105f,24);
            rankSummary.color = Color.white;
            rankScroll.onValueChanged.AddListener(_ => UpdateRankFooter());

            var info = AddImageBox(frame,"Rank details",.056f,.04f,.944f,.85f,FromHex("E0EFFF"));
            rankSeason = ProfileText(info,"Season","",0,.8f,1,.855f,23);
            ProfileText(info,"Rules","Monthly ranking",0,.82f,1,.97f,34);
            ProfileText(info,"Scoring","Each level win adds 100 points.",0,.70f,1,.82f,25);
            ProfileText(info,"Rewards","Reward preview",0,.54f,1,.66f,30);
            void Reward(string position, string gold, float y)
            {
                var line = AddImageBox(info,"Reward",0,y,1,y+.10f,FromHex("FFF4CC"));
                ProfileText(line,"Position",position,.04f,0,.42f,1,26);
                ProfileText(line,"Gold",gold,.44f,0,.97f,1,26);
            }
            Reward("#1","1,000 gold",.43f);
            Reward("#2 - 3","500 gold",.31f);
            Reward("#4 - 10","250 gold",.19f);
            void Details(bool show)
            {
                info.gameObject.SetActive(show);
                board.gameObject.SetActive(!show);
            }
            AddHomeControl(info,"Back to ranks",null,"Back",.23f,.01f,.77f,.15f,HomeTone.Lime,()=>Details(false));
            var help = AddIconButton(frame,"Rank info",settingsIcon,0,.875f,.146f,.997f,
                ()=>Details(!info.gameObject.activeSelf));
            var face = AddImage(help.transform,"Info face",Color.white,false);
            face.sprite = BuildPassInfoFace();
            face.preserveAspect = true;
            Place(face.rectTransform,.13f,.314f,.87f,.744f);
            showRankDetails = Details;
            featurePanels.Add(overlay);
            overlay.gameObject.SetActive(false);
        }

        // One shared texture per finish. Keep the highlight and the lower bevel
        // inside the rounded silhouette so the viewport can clip rows cleanly.
        private static Sprite RankSurface(string light, string dark, int width=448, int height=64, int radius=22)
        {
            var texture = new Texture2D(width,height,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width*height];
            Color top = FromHex(light), bottom = FromHex(dark);
            for (int y=0; y<height; y++)
            {
                var fill = Color.Lerp(bottom,top,y/(float)height);
                for (int x=0; x<width; x++)
                {
                    float dx = Mathf.Max(0,radius-Mathf.Min(x,width-1-x));
                    float dy = Mathf.Max(0,radius-Mathf.Min(y,height-1-y));
                    float inset = radius+1-Mathf.Sqrt(dx*dx+dy*dy);
                    var color = fill;
                    if (inset < 4 && y < height/2) color = Color.Lerp(fill,Color.black,.18f);
                    if (inset < 2 && y >= height/2) color = Color.Lerp(fill,Color.white,.42f);
                    color.a = Mathf.Clamp01(inset);
                    pixels[y*width+x] = color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return Sprite.Create(texture,new Rect(0,0,width,height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }

        private Action<int> BuildRankCell(RectTransform parent)
        {
            var bg = AddImage(parent,"Rank card",Color.white,false);
            Stretch(bg.rectTransform);
            var shadow = bg.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.03f,.1f,.27f,.56f);
            shadow.effectDistance = Vector2.down*3;
            var medal = NewRect("Medal",parent);
            Place(medal,.025f,.07f,.122f,.97f);
            var ribbon = AddImageBox(medal,"Ribbon",.24f,.01f,.76f,.48f,Color.white).GetComponent<Image>();
            Image Coin(string name,float inset)
            {
                var layer = AddImage(medal,name,Color.white,false);
                layer.sprite = FlowSlimeView.CircleSprite;
                layer.preserveAspect = true;
                Place(layer.rectTransform,inset,.14f+inset,1-inset,1-inset);
                return layer;
            }
            var rim = Coin("Rim",0);
            var ring = Coin("Ring",.045f);
            var center = Coin("Center",.125f);
            var place = ProfileText(parent,"Position","",.005f,0,.142f,1,30);
            var icon = NewRect("Avatar",parent);
            Place(icon,.14f,-.02f,.294f,1.09f);
            var slime = new FlowSlimeView(icon,font,"Avatar",false,collectionPreview:true,drawShadow:true);
            var player = ProfileText(parent,"Name","",.307f,0,.748f,1,28,TextAnchor.MiddleLeft);
            var caption = ProfileText(parent,"Score label","Score",.755f,.50f,.977f,.98f,21);
            var chip = AddImageBox(parent,"Score background",.764f,.16f,.965f,.56f,Color.white);
            var points = ProfileText(chip,"Score","",0,-.12f,1,1.12f,24);
            points.color = Color.white;
            var outline = points.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1,-1);
            return index =>
            {
                var (name,score,self) = ranks[index];
                slime.SetSpecies(self ? ProfileAvatar : 1 + index % 10,FromHex("86E9D1"),false);
                bg.sprite = rankSkins[self ? 4 : Mathf.Min(3,index)];
                Color ink = FromHex(index switch {
                    0 => "A24419", 1 => "3E5485", 2 => "843415", _ => "514493"
                });
                medal.gameObject.SetActive(index<3);
                if (index<3)
                {
                    rim.color = ink;
                    ring.color = FromHex(index==0 ? "FFF791" : index==1 ? "FFFFFF" : "FFDF92");
                    center.color = FromHex(index==0 ? "FFC018" : index==1 ? "B8CFF3" : "EE8A37");
                    ribbon.color = FromHex(index==0 ? "FF4557" : index==1 ? "37DBFE" : "54D58D");
                }
                place.rectTransform.anchoredPosition = index<3 ? Vector2.up*4 : Vector2.zero;
                place.fontSize = place.resizeTextMaxSize = index<3 ? 24 : 30;
                place.text = (index+1).ToString();
                place.color = self && index>=3 ? FromHex("194C10") : ink;
                player.text = self ? ProfileName : name;
                player.color = caption.color = self ? FromHex("174C10") : ink;
                chip.GetComponent<Image>().color = self ? FromHex("469A00") : new Color(ink.r,ink.g,ink.b,.29f);
                outline.effectColor = self ? FromHex("336700") : ink;
                points.text = score.ToString("N0");
            };
        }
        private void OpenRank()
        {
            if (!game.RankUnlocked) return;
            OpenFeature(rankArea);
            showRankDetails(false);
            rankSeason.text = DateTime.UtcNow.ToString("MMMM yyyy",System.Globalization.CultureInfo.InvariantCulture);
            ranks.Clear();
            ranks.Add(("You",game.MonthlyScore,true));
            int seed = Math.Abs((game.MonthlySeason ?? "").GetHashCode() % 31);
            for (int i = 0; i < 10; i++)
                ranks.Add(("Slime Scout " + (i + 1), Mathf.Max(0,1200 - i * 93 + seed),false));
            ranks.Sort((a,b) => b.score.CompareTo(a.score));

            // The offline roster is small. Bind each row once, including those off screen.
            int count = ranks.Count;
            rankScroll.StopMovement();
            Place(rankList,0,1 - count/(float)VisibleRows,1,1);
            rankList.anchoredPosition = Vector2.zero;
            while (rankCells.Count < ranks.Count)
            {
                int i = rankCells.Count;
                var row = NewRect("Rank row",rankList);
                Place(row,0,1-(i+.95f)/count,1,1-(i+.05f)/count);
                rankCells.Add(BuildRankCell(row));
            }
            for (int i = 0; i < ranks.Count; i++) rankCells[i](i);
            playerIndex = ranks.FindIndex(r => r.self);
            currentPlayerRow(playerIndex);
            rankSummary.text = $"Your wins: {game.MonthlyWins}     +100 points per win";
            UpdateRankFooter();
        }

        private void UpdateRankFooter()
        {
            float height = rankScroll.viewport.rect.height;
            float first = height > 0 ? rankList.anchoredPosition.y * VisibleRows / height : 0;
            int row = playerIndex;
            bool visible = (row + .05f >= first && row + .95f <= first + VisibleRows);
            pinnedRank.gameObject.SetActive(!visible);
            rankSummary.gameObject.SetActive(visible);
        }
    }
}
