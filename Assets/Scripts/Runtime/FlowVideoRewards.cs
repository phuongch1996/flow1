using System;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowGame
    {
        internal static readonly (int Coins, int Minutes)[] VideoRewards =
            { (100,0), (100,15), (150,0), (150,30), (200,30) };
        const string VideoDateKey = "FLow.Video.Date", VideoCountKey = "FLow.Video.Count";
        internal FlowVideoAds videoAds;
        internal int VideoDay => LocalCalendarDate;
        internal int VideoProgress => PlayerPrefs.GetInt(VideoDateKey) == VideoDay
            ? Mathf.Clamp(PlayerPrefs.GetInt(VideoCountKey), 0, VideoRewards.Length) : 0;

        private Action<Action<bool>> RewardVideoProvider()
        {
            if (ShowRewardedSpeedAd != null) return ShowRewardedSpeedAd;
            if (Application.isEditor || !Application.isMobilePlatform) return done => done(true);
            if (videoAds != null && videoAds.CanShow) return videoAds.Show;
            return null;
        }

        internal void WatchVideo(Action<string,int> result)
        {
            int day = VideoDay, step = VideoProgress;
            if (playing || loading || speedAdPending || step >= VideoRewards.Length) return;
            var provider = RewardVideoProvider();
            if (provider == null) { result("Video unavailable", 0); return; }
            RequestRewardedAd(error =>
            {
                if (error != null) { result("Video not completed",0); return; }
                if (day != VideoDay || step != VideoProgress) { result("Rewards refreshed",0); return; }
                var (coins, minutes) = VideoRewards[step];
                int before = gold;
                SetGold((int)Math.Min(int.MaxValue, (long)gold + coins));
                if (minutes > 0)
                {
                    infiniteUntil = Math.Max(UtcSeconds, infiniteUntil) + minutes * 60L;
                    PlayerPrefs.SetString(PassKey + ".Life", infiniteUntil.ToString());
                }
                PlayerPrefs.SetInt(VideoDateKey,day);
                PlayerPrefs.SetInt(VideoCountKey,step+1);
                PlayerPrefs.Save();
                result("",gold-before);
                RefreshHeartDisplay(true);
            }, onHome:true, provider:provider);
        }
    }

    public sealed partial class FlowUI
    {
        Action<float> tickVideos;
        Action refreshPrivacy;

        void BuildVideoRewards()
        {
            var rewards = FlowGame.VideoRewards;
            var cocoa = FromHex("652E0D");
            var video = LoadFlowSprite("VideoReward");
            var hot = AddImage(home,"Video Rewards",Color.clear,false);
            Place(hot.rectTransform,.025f,.56f,.235f,.68f);
            var badge = NewRect("Video badge",hot.transform);
            var pill = HomeBadgeFrame(badge,"Video counter");
            var art = NewRect("Video artwork", badge);
            Place(art,.116f,.118f,.874f,.997f);
            var clap = VideoBadge(art,video.texture);
            pill.SetAsLastSibling();
            var counter = AddText(pill,"Video progress","",25,FontStyle.Bold,FromHex("50203E"),TextAnchor.MiddleCenter);
            counter.resizeTextForBestFit = true;
            counter.resizeTextMaxSize = 25;
            Stretch(counter.rectTransform);
            var dot = AddImageBox(badge,"New rewards",.73f,.81f,.91f,1f,FromHex("F62819"));
            dot.GetComponent<Image>().sprite = roundButton;

            var overlay = NewRect("Video overlay",contentArea);
            Stretch(overlay);
            var shade = AddImage(overlay,"Dim",new Color(.14f,.07f,.1f,.68f),false);
            Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var area = NewRect("Video area",overlay);
            Place(area,.085f,.045f,.915f,.895f);
            var slot = PopupGoldSlot(overlay);
            var panel = RewardFrame(area,"Video panel","Video Rewards");
            panel.GetComponent<AspectRatioFitter>().aspectRatio = 330f / 520f;
            AddFrameClose(panel,"Close video rewards");
            featurePanels.Add(overlay);
            overlay.gameObject.SetActive(false);

            var coins = new RectTransform[rewards.Length];
            var rows = new Image[rewards.Length];
            var centers = new Image[rewards.Length];
            var rims = new Image[rewards.Length];
            var checks = new Image[rewards.Length];
            var arrows = new RectTransform[rewards.Length];
            void Amount(Transform row,float center,string value)
            {
                var text = AddText(row,"Amount",value,27,FontStyle.Bold,Color.white,TextAnchor.MiddleCenter);
                Place(text.rectTransform,center-.17f,.045f,center+.17f,.45f);
                text.resizeTextForBestFit = true;
                text.resizeTextMaxSize = 27;
                var edge = text.gameObject.AddComponent<Outline>();
                edge.effectColor = cocoa;
                edge.effectDistance = new Vector2(2,-2);
            }
            for(int i=0;i<rewards.Length;i++)
            {
                var (gold,minutes) = rewards[i];
                float y = .216f + i*.119f, inset = i==0 ? .234f : .15f;
                var row = AddImageBox(panel,"Video step "+(i+1),inset,y,1-inset,y+.109f,Color.white);
                rows[i] = row.GetComponent<Image>();
                rows[i].sprite = roundButton;
                rims[i] = AddImageBox(row,"Rim",.012f,.06f,.988f,.97f,Color.white).GetComponent<Image>();
                rims[i].sprite = roundButton;
                centers[i] = AddImageBox(row,"Face",.026f,.11f,.974f,.925f,Color.white).GetComponent<Image>();
                float x = minutes>0 ? .345f : .5f;
                coins[i] = AddIcon(row,"coin",x-.12f,.415f,x+.12f,.895f).rectTransform;
                Amount(row,x,gold.ToString());
                if(minutes>0)
                {
                    BoosterArt(row,"BattlePass/Infinite",.55f,.415f,.76f,.895f);
                    Amount(row,.655f,minutes+"M");
                }
                checks[i] = BoosterArt(row,"BattlePass/Check",.805f,.29f,.96f,.71f);
                var pair = arrows[i] = NewRect("Next reward",row);
                Stretch(pair);
                var left = AddIcon(pair,"play",-.12f,.27f,-.01f,.73f);
                var right = AddIcon(pair,"play",1.01f,.27f,1.12f,.73f);
                left.color = right.color = FromHex("4E981D");
                right.rectTransform.localScale = new Vector3(-1,1,1);
            }

            int today = -1, current = -1;
            var status = AddText(panel,"Video status","",24,FontStyle.Bold,cocoa,TextAnchor.MiddleCenter);
            Button watch = null;
            watch = AddHomeControl(panel,"Watch Video",null,"Watch Video",.19f,.11f,.81f,.206f,HomeTone.Lime,Watch);
            var caption = watch.GetComponentInChildren<Text>();
            Place(caption.rectTransform,.235f,.16f,.965f,.93f);
            caption.resizeTextMaxSize = 32;
            var icon = AddImage(watch.transform,"Video icon",Color.white,false);
            icon.sprite = video;
            icon.preserveAspect = true;
            Place(icon.rectTransform,.06f,.16f,.245f,.89f);
            status.resizeTextForBestFit = true;
            status.resizeTextMaxSize = 27;
            void Refresh(string message)
            {
                if(today != game.VideoDay) dot.gameObject.SetActive(true);
                today = game.VideoDay;
                current = game.VideoProgress;
                counter.text = current+"/"+rewards.Length;
                bool all = current == rewards.Length;
                watch.gameObject.SetActive(!all);
                watch.interactable = !game.IsSpeedAdPending;
                status.text = all ? "All rewards claimed" : message;
                Place(status.rectTransform,.08f,all ? .105f : .07f,.92f,all ? .19f : .108f);
                for(int i=0;i<rows.Length;i++)
                {
                    bool claimed = i<current;
                    rows[i].color = FromHex(claimed?"777069":"B1711D");
                    rims[i].color = FromHex(claimed?"A49D97":"FFD469");
                    centers[i].color = FromHex(claimed?"CAC5BF":"FFF9E7");
                    coins[i].GetComponent<Image>().color = claimed ? Color.gray : Color.white;
                    checks[i].gameObject.SetActive(claimed);
                    arrows[i].gameObject.SetActive(i==current);
                }
            }
            void Watch()
            {
                if(game.IsSpeedAdPending || current>=coins.Length) return;
                var origin = coins[current];
                game.WatchVideo((error,amount) =>
                {
                    Refresh(error);
                    FlyGold(origin,amount);
                });
                if(game.IsSpeedAdPending) Refresh("Opening video...");
            }
            var videoButton = AddPressButton(hot,() =>
            {
                Refresh("");
                dot.gameObject.SetActive(false);
                OpenFeature(area,slot);
            });
            SetHomePressTarget(videoButton,art);
            Refresh("");
            float nextCheck = 0;
            tickVideos = time =>
            {
                if(!home.gameObject.activeInHierarchy) return;
                if(time >= nextCheck)
                {
                    nextCheck = time + 1f;
                    if(today!=game.VideoDay || current!=game.VideoProgress) Refresh("");
                }
                if(overlay.gameObject.activeSelf && current<arrows.Length)
                    arrows[current].localScale = new Vector3(1f+.02f*Mathf.Sin(5f*time),1,1);
                float t = Mathf.Repeat(time,3.6f);
                float angle = t<1f ? 0 : t<1.18f ? 18*Mathf.Pow((t-1)/.18f,2) :
                    Mathf.SmoothStep(18,0,(t-1.42f)/.73f);
                clap.localRotation = Quaternion.Euler(0,0,-angle);
            };
        }

        RectTransform VideoBadge(RectTransform parent, Texture2D sheet)
        {
            // Split the clapper at the hinge in the source badge's 187-unit coordinate system.
            var basePixels = sheet.GetPixels32();
            var arm = new Color32[basePixels.Length];
            for(int i=0;i<basePixels.Length;i++)
            {
                float x = (i%sheet.width+.5f)*187/sheet.width;
                float y = 187-(i/sheet.width+.5f)*187/sheet.height;
                // Discard the old blue disc and silver rim, retaining the moving clapper.
                if (y >= 150 || (x-93.5f)*(x-93.5f)+(y-93.5f)*(y-93.5f) > 82*82 || basePixels[i].b > basePixels[i].r + 85)
                {
                    basePixels[i] = default;
                    continue;
                }
                if(x<34 || x>141 || y<Mathf.Max(24,78-.44f*x) ||
                   y>=104-.44f*x || (x<73 && y>=Mathf.Max(64,64+.74f*(x-49)))) continue;
                arm[i] = basePixels[i];
                basePixels[i] = default;
            }
            RectTransform Layer(string name,Color32[] pixels)
            {
                var tex = new Texture2D(sheet.width,sheet.height,TextureFormat.RGBA32,false);
                tex.SetPixels32(pixels);
                tex.Apply(false,true);
                var image = AddImage(parent,name,Color.white,false);
                image.sprite = Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),Vector2.one*.5f);
                image.rectTransform.pivot = new Vector2(48f/187,116f/187);
                image.rectTransform.anchorMin = new Vector2(0,.11f);
                image.rectTransform.anchorMax = Vector2.one;
                image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
                return image.rectTransform;
            }
            Layer("Clapperboard",basePixels);
            return Layer("Clapper",arm);
        }
    }
}
