using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowUI
    {
        RectTransform spinRotor;
        RectTransform cardExitPanel;
        Action cardGiveUp;
        bool CardExitOpen=>cardExitPanel && cardExitPanel.gameObject.activeSelf;

        // RID 10750 sorts ascending, RID 10752 advances only on Give Up.
        void ConfirmEventExit(Action afterRush,Action otherwise)
        {
            if(CardExitOpen || (rushExitPanel && rushExitPanel.gameObject.activeSelf))return;
            void Next()=>ConfirmRushExit(afterRush,otherwise);
            if(!game.WarnCardExit){Next();return;}
            if(!cardExitPanel)
            {
                cardExitPanel=NewRect("CardCollectionFailedConfirm",contentArea);
                Stretch(cardExitPanel);
                var shade=AddImage(cardExitPanel,"Dim",new Color(.08f,.06f,.1f,.72f),false);
                Stretch(shade.rectTransform);
                shade.raycastTarget=true;
                var area=NewRect("Confirm area",cardExitPanel);
                Place(area,.06f,.15f,.94f,.85f);
                var panel=RewardFrame(area,"Card exit","Card Collection");
                AddIconButton(panel,"Cancel",closeIcon,.85f,.81f,.99f,.95f,()=>ResolveCardExit(false));
                EventArt(panel,"Pack",.29f,.54f,.71f,.82f);
                ProfileText(panel,"Penalty","Leave now and you lose the chance to win this card.",.08f,.35f,.92f,.53f,26);
                AddHomeControl(panel,"Keep playing",null,"Keep playing",.16f,.205f,.84f,.335f,HomeTone.Lime,()=>ResolveCardExit(false));
                AddHomeControl(panel,"Give up",null,"Give up",.16f,.055f,.84f,.185f,HomeTone.Orange,()=>ResolveCardExit(true));
                RegisterPopup(cardExitPanel,panel);
            }
            cardGiveUp=Next;
            cardExitPanel.SetAsLastSibling();
            cardExitPanel.gameObject.SetActive(true);
            PlayPopup(cardExitPanel);
        }

        void ResolveCardExit(bool giveUp)
        {
            if(!CardExitOpen)return;
            var callback=cardGiveUp;
            cardGiveUp=null;
            cardExitPanel.gameObject.SetActive(false);
            if(giveUp)callback?.Invoke();
        }

        RectTransform albumFocus;
        bool waitingAlbumShow;
        int focusSeason;

        // RID 12426-12427 and 11881. Leave the real Home button as the tap target.
        void FocusAlbumButton()
        {
            if(!game.CanCollect || progress.albumTutorial || !cardsHomeBtn.gameObject.activeInHierarchy)return;
            focusSeason=progress.dropSeasonId;
            if(!albumFocus)
            {
                albumFocus=NewRect("CardCollectionTutorialFocus",home);
                Stretch(albumFocus);
                featurePanels.Add(albumFocus);
                var target=(RectTransform)cardsHomeBtn.transform;
                var center=(target.anchorMin+target.anchorMax)*.5f;
                // Adapt the 300x300 source focus to the narrower gap between Home buttons.
                float width=Mathf.Min(300f/1080f,target.anchorMax.x-target.anchorMin.x+.026f);
                float height=target.anchorMax.y-target.anchorMin.y+.012f;
                float l=Mathf.Max(0,center.x-width/2),r=center.x+width/2,b=center.y-height/2,t=center.y+height/2;
                void Shade(float x,float y,float right,float top)
                {
                    var img=AddImage(albumFocus,"Shade",new Color(0,0,0,.98f),false);
                    Place(img.rectTransform,x,y,right,top);
                    img.raycastTarget=true;
                }
                Shade(0,0,1,b);Shade(0,t,1,1);Shade(0,b,l,t);Shade(r,b,1,t);
                var hint=ProfileText(albumFocus,"Hint","Tap Cards to open your album!",r+.015f,b,.98f,t,32);
                hint.color=Color.white;
                hint.raycastTarget=false;
            }
            albumFocus.SetAsLastSibling();
            albumFocus.gameObject.SetActive(true);
        }

        void TickAlbumTutorial()
        {
            if(albumFocus && albumFocus.gameObject.activeSelf &&
                (!game.CanCollect || progress.albumTutorial || progress.dropSeasonId!=focusSeason ||
                 game.HasCardPresentation || game.NextAlbumReward()>=0 || !cardsHomeBtn.gameObject.activeInHierarchy))
                albumFocus.gameObject.SetActive(false);
            if(!waitingAlbumShow)return;
            if(currentEvent!=EventPage.Cards || !eventSheet.gameObject.activeInHierarchy ||
                displayedAlbumSeason!=progress.dropSeasonId || !game.CanCollect)
            {waitingAlbumShow=false;return;}
            if(entrances.Exists(e=>e.Body==eventsArea))return;
            waitingAlbumShow=false;
            if(game.HasCardPresentation || game.NextAlbumReward()>=0){ContinueAlbumQueue();return;}
            // RID 11941 marks TutorialShown only when the album has finished opening.
            if(progress.albumTutorial)return;
            game.AcknowledgeAlbumTutorial();
            ShowAlbumGuide();
        }

        void ShowAlbumGuide()
        {
            foreach(Transform child in eventSheet)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
            waitingAlbumShow=false;
            eventClock=null;
            var title=eventsPanel.Find("Title").GetComponent<Text>();
            title.text="How to play";
            var panel=NewRect("CardCollectionTutorialPopup",eventSheet);
            Stretch(panel);
            EventArt(panel,"Pack",.29f,.59f,.71f,.95f);
            ProfileText(panel,"Cards","Win levels to collect cards.",.03f,.48f,.97f,.59f,25);
            ProfileText(panel,"Sets","Complete a set of 9 for rewards. Collect all 54 for the album prize.",.04f,.32f,.96f,.48f,22);
            ProfileText(panel,"Tickets","Duplicates give Lucky Spin tickets.",.04f,.2f,.96f,.32f,21);
            AddHomeControl(panel,"View album",null,"View album",.17f,.025f,.83f,.18f,HomeTone.Lime,()=>ShowEvents(EventPage.Cards));
        }

        void ShowAlbumIntroduction()
        {
            foreach(Transform child in eventSheet)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
            waitingAlbumShow=false;
            eventClock=null;
            eventsPanel.Find("Title").GetComponent<Text>().text="Card Collection";
            var intro=NewRect("CardCollectionIntroductionPopup",eventSheet);
            Stretch(intro);
            for(int i=0;i<3;i++)
            {
                float x=.05f+.30f*i;
                var card=EventArt(intro,"Card"+(albumPage*9+i+1),x,.49f,x+.29f,.86f);
                card.rectTransform.localRotation=Quaternion.Euler(0,0,10*(1-i));
            }
            ProfileText(intro,"Intro","Six sets. One album prize!",.03f,.29f,.97f,.48f,29);
            AddHomeControl(intro,"Open guide",null,"How to play",.17f,.08f,.83f,.235f,HomeTone.Lime,ShowAlbumGuide);
        }

        void ContinueAlbumQueue()
        {
            int next=game.NextAlbumSet();
            if(next>=0)albumPage=next;
            ShowEvents(EventPage.Cards);
        }

        void ShowAlbumArchive()
        {
            foreach(Transform child in eventSheet) {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
            var trophies = progress.ownedAlbumCardIds;
            int total = trophies?.Count ?? 0;
            Caption($"Album Archive  •  {total} collected cards",.83f,.93f,24);
            if (total == 0)
            {
                Caption("Collect cards across album seasons to build your permanent trophy archive.",.42f,.68f,20);
            }
            else
            {
                var viewport = AddImage(eventSheet, "Archive viewport", FromHex("E9DEC5"));
                Place(viewport.rectTransform, .03f, .14f, .97f, .81f);
                viewport.raycastTarget = true;
                viewport.gameObject.AddComponent<RectMask2D>();
                var scroll = viewport.gameObject.AddComponent<ScrollRect>();
                scroll.viewport = viewport.rectTransform;
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 45;
                var grid = NewRect("Archive cards", viewport.transform);
                grid.pivot = Vector2.up;
                scroll.content = grid;
                int cols = 3;
                int rows = Mathf.CeilToInt(total / (float)cols);
                float visibleRows = 3.2f;
                float contentH = Math.Max(1f, rows / visibleRows);
                Place(grid, 0, 1f - contentH, 1, 1);
                for (int idx = 0; idx < total; idx++)
                {
                    string entry = trophies[idx];
                    int sep = entry.IndexOf(':');
                    int seasonId = 0, cardNum = 1;
                    if (sep > 0)
                    {
                        int.TryParse(entry.Substring(0, sep), out seasonId);
                        int.TryParse(entry.Substring(sep + 1), out cardNum);
                    }
                    int cardIdx = Mathf.Clamp(cardNum - 1, 0, game.Schedule.cards.Length - 1);
                    var card = game.Schedule.cards[cardIdx];
                    int r = idx / cols, c = idx % cols;
                    float x = .02f + c * .325f;
                    float top = 1f - r / (float)rows;
                    float bot = 1f - (r + .94f) / (float)rows;
                    var tile = AddImageBox(grid, "Trophy " + entry, x, bot, x + .31f, top, FromHex("FFF6CF"));
                    EventArt(tile, "Card" + (cardIdx + 1), .08f, .24f, .92f, .86f);
                    AddPressButton(tile.GetComponent<Image>(),()=>ReviewAlbumCard(cardIdx,tile,seasonId));
                    ProfileText(tile, "Season", "S" + seasonId, .02f, .76f, .38f, .98f, 13);
                    ProfileText(tile, "Title", card.title, .02f, .01f, .98f, .24f, 13);
                }
            }
            Nav("Back to album",.24f,.01f,.76f,.115f,()=>ShowEvents(EventPage.Cards));
        }

        RectTransform albumTopic,albumOverlay,albumGrid,reviewSource;
        static Material missingCardMaterial;
        static void ShowMissingCard(Image art,float opacity)
        {
            if(!missingCardMaterial)
                missingCardMaterial=new Material(Resources.Load<Shader>("Flow/Events/AlbumMissing")){hideFlags=HideFlags.HideAndDontSave};
            art.material=missingCardMaterial;
            art.color=new Color(1,1,1,opacity);
        }
        readonly System.Collections.Generic.Queue<int> pageTurns=new();
        bool turningAlbum;
        int turnGeneration;
        readonly RectTransform[] albumTiles=new RectTransform[9];
        Text topicLabel,topicPrize;
        static readonly Color[] AlbumColors={FromHex("B4404B"),FromHex("217A72"),FromHex("8657AB"),FromHex("3173AD"),FromHex("AD5928"),FromHex("A32C50")};

        void StopAlbumPage()
        {
            if(albumTopic && albumTopic.gameObject.activeInHierarchy && displayedAlbumSeason==progress.dropSeasonId)
                game.MarkSetViewed(albumPage);
            ++turnGeneration;
            pageTurns.Clear();
            turningAlbum=false;
            albumTopic=albumOverlay=albumGrid=reviewSource=null;
        }
        void ClearAlbumSurface()
        {
            StopAlbumPage();
            foreach(Transform child in eventSheet)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
            eventClock=Caption(ClockText(),.91f,1,26);
        }
        void AlbumOverview()
        {
            int total=progress.Count();
            var bar=AddImageBox(eventSheet,"Album progress",.025f,.799f,.69f,.90f,FromHex("703B30"));
            if(total>0)AddImageBox(bar,"Collected",0,0,total/54f,1,FromHex("338352"));
            ProfileText(bar,"Progress",total==54?"Complete!":total+" / 54 cards",0,0,1,1,23).color=Color.white;
            AddHomeControl(eventSheet,"Grand preview",null,"Prize",.71f,.79f,.98f,.906f,HomeTone.Orange,()=>PreviewAlbumReward(6));
            for(int i=0;i<6;i++)
            {
                int set=i,amount=progress.Count(9*i,9);
                float x=.022f+(i%3)*.322f,y=.48f-(i/3)*.29f;
                var cover=AddImageBox(eventSheet,"Topic "+i,x,y,x+.309f,y+.276f,AlbumColors[i]);
                var face=cover.GetComponent<Image>();
                face.raycastTarget=true;
                AddPressButton(face,()=>OpenAlbumTopic(set));
                ProfileText(cover,"Name",collectionNames[i],.025f,.745f,.975f,.985f,21).color=Color.white;
                EventArt(cover,"Card"+(9*i+1),.08f,.235f,.92f,.75f);
                var meter=AddImageBox(cover,"Meter",.065f,.045f,.935f,.225f,FromHex("492433"));
                if(amount>0)AddImageBox(meter,"Fill",0,0,amount/9f,1,FromHex("428851"));
                ProfileText(meter,"Count",(progress.sets&(1<<i))!=0?"Collected":amount+" / 9",0,0,1,1,17).color=Color.white;
                if((progress.unseenCards&(511L<<(9*i)))!=0)
                {
                    var badge=AddImageBox(cover,"New",.56f,.49f,1,.70f,FromHex("A52125"));
                    ProfileText(badge,"Label","NEW",0,0,1,1,16).color=Color.white;
                }
            }
            Nav("Guide",.02f,.094f,.30f,.18f,ShowAlbumIntroduction);
            Nav("Archive",.315f,.094f,.62f,.18f,ShowAlbumArchive);
            Nav("Lucky Spin",.635f,.094f,.98f,.18f,()=>ShowEvents(EventPage.Spin));
            EventArt(eventSheet,"currency_ticket_spin",.31f,.001f,.43f,.084f);
            ProfileText(eventSheet,"Tickets",progress.tokens.ToString(),.43f,0,.61f,.085f,19);
            Nav("Packs",.65f,.002f,.98f,.085f,()=>{ClearAlbumSurface();PreviewCardShop(true);});
        }
        void OpenAlbumTopic(int set)
        {
            ClearAlbumSurface();
            albumPage=set;
            albumTopic=NewRect("CardCollectionTopic",eventSheet);
            Place(albumTopic,.01f,.005f,.99f,.91f);
            var panel=albumTopic;
            AddHomeControl(panel,"Previous",null,"<",.01f,.883f,.16f,1,HomeTone.Orange,()=>ChangeSet(-1));
            AddHomeControl(panel,"Next",null,">",.84f,.883f,.99f,1,HomeTone.Orange,()=>ChangeSet(1));
            topicLabel=ProfileText(panel,"Topic","",.16f,.883f,.84f,1,25);
            albumGrid=NewRect("Grid",panel);
            Place(albumGrid,0,.145f,1,.873f);
            for(int j=0;j<9;j++)BindAlbumTile(j,set);
            AddHomeControl(panel,"All topics",null,"Album",.01f,.004f,.33f,.125f,HomeTone.Orange,()=>ShowEvents(EventPage.Cards));
            var bubble=AddHomeControl(panel,"CardCollectionTopicBubbleReward",null,"",.35f,.004f,.99f,.125f,HomeTone.Lime,()=>{
                if(!turningAlbum)PreviewAlbumReward(albumPage);
            });
            EventArt(bubble.transform,"Chest1Close",.035f,.075f,.28f,.92f);
            topicPrize=ProfileText(bubble.transform,"Status","",.28f,.055f,.97f,.96f,20);
            UpdateTopicTitle();
        }
        void UpdateTopicTitle()
        {
            topicLabel.text=collectionNames[albumPage]+"   "+progress.Count(albumPage*9,9)+"/9";
            topicPrize.text=(progress.sets&(1<<albumPage))!=0?"Collected":"Set rewards";
        }
        void BindAlbumTile(int j,int set)
        {
            var old=albumTiles[j];
            if(old){old.gameObject.SetActive(false);UnityEngine.Object.Destroy(old.gameObject);}
            int id=set*9+j;
            var card=game.Schedule.cards[id];
            bool owned=progress.Has(id);
            float x=.018f+j%3*.326f,y=.674f-j/3*.331f;
            var tile=AddImageBox(albumGrid,"Card "+(id+1),x,y,x+.31f,y+.318f,owned?AlbumColors[set]:FromHex("816C62"));
            albumTiles[j]=tile;
            var img=tile.GetComponent<Image>();
            img.raycastTarget=true;
            AddPressButton(img,()=>{if(!turningAlbum)ReviewAlbumCard(id,tile);});
            var art=EventArt(tile,"Card"+(id+1),.07f,.19f,.93f,.82f);
            if(!owned)ShowMissingCard(art,.48f);
            AlbumStars(tile,card.stars,owned);
            ProfileText(tile,"Name",owned?card.title:"?",.03f,.005f,.97f,.207f,16).color=Color.white;
            if(owned && (progress.unseenCards&(1L<<id))!=0)
            {
                var badge=AddImageBox(tile,"New",.55f,.48f,1,.72f,FromHex("A52125"));
                ProfileText(badge,"Label","NEW",0,0,1,1,16).color=Color.white;
            }
        }
        void AlbumStars(RectTransform tile,int stars,bool owned)
        {
            for(int i=0;i<stars;i++)
            {
                float x=.5f+.15f*(i-stars*.5f);
                var star=EventArt(tile,"Star",x,.795f,x+.15f,.989f);
                if(!owned)star.color=Color.gray;
            }
        }
        void CloseAlbumOverlay(RectTransform view)
        {
            if(!view || view!=albumOverlay)return;
            if(reviewSource)reviewSource.gameObject.SetActive(true);
            reviewSource=null;
            view.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(view.gameObject);
            albumOverlay=null;
        }
        RectTransform AlbumOverlay(string id)
        {
            var dim=AddImageBox(eventSheet,id,0,0,1,1,new Color(.08f,.045f,.13f,.94f));
            dim.GetComponent<Image>().raycastTarget=true;
            albumOverlay=dim;
            AddHomeControl(dim,"Close",null,"Close",.26f,.045f,.74f,.17f,HomeTone.Lime,()=>CloseAlbumOverlay(dim));
            return dim;
        }
        void ReviewAlbumCard(int id,RectTransform source,int? archivedSeason=null)
        {
            if(albumOverlay || turningAlbum)return;
            game.Audio.EventSound("ReviewCard");
            bool owned=archivedSeason.HasValue || progress.Has(id);
            var data=game.Schedule.cards[id];
            var view=AlbumOverlay("CardViewPopup");
            var card=AddImageBox(view,"Card face",.195f,.315f,.805f,.93f,owned?AlbumColors[id/9]:FromHex("645969"));
            var art=EventArt(card,"Card"+(id+1),.05f,.17f,.95f,.805f);
            if(!owned)ShowMissingCard(art,1);
            AlbumStars(card,data.stars,owned);
            ProfileText(card,"Title",data.title,.02f,.01f,.98f,.17f,25).color=Color.white;
            ProfileText(view,"Status",archivedSeason.HasValue?"Season "+archivedSeason.Value:owned?"Duplicate: +"+game.Schedule.DuplicateTickets(id)+" Lucky Spin tickets":"Not collected",.035f,.177f,.965f,.31f,23).color=Color.white;
            if(source.Find("New") is Transform badge)badge.gameObject.SetActive(false);
            game.StartCoroutine(ZoomAlbumCard(view,source,card));
        }
        IEnumerator ZoomAlbumCard(RectTransform view,RectTransform source,RectTransform card)
        {
            Canvas.ForceUpdateCanvases();
            var from=card.parent.InverseTransformPoint(source.TransformPoint(source.rect.center));
            var delta=(Vector2)(from-card.localPosition);
            float scale=Mathf.Min(source.rect.width/Mathf.Max(1,card.rect.width),source.rect.height/Mathf.Max(1,card.rect.height));
            reviewSource=source;
            source.gameObject.SetActive(false);
            var close=view.GetComponentInChildren<Button>();
            close.interactable=false;
            for(float t=0;t<.25f;t+=Time.unscaledDeltaTime)
            {
                if(!view || !view.gameObject.activeInHierarchy)yield break;
                // CardViewPopupAnimationConfig, Hermite tangents (2,0) and (2,-0.19256872).
                float u=1-Mathf.Clamp01(t/.2f),v=t/.25f;
                card.anchoredPosition=delta*(u*u);
                float ease=v*(2-v)+.19256872f*v*v*(1-v);
                card.localScale=Vector3.one*Mathf.LerpUnclamped(scale,1,ease);
                yield return null;
            }
            if(card){card.anchoredPosition=Vector2.zero;card.localScale=Vector3.one;close.interactable=true;}
        }
        void PreviewAlbumReward(int key)
        {
            if(albumOverlay || turningAlbum)return;
            bool grand=key==FlowGame.FinalAlbumReward;
            var view=AlbumOverlay(grand?"Grand reward preview":"Topic reward preview");
            ProfileText(view,"Preview",grand?"Album prize":collectionNames[key]+" rewards",.04f,.73f,.96f,.90f,31).color=Color.white;
            DrawAlbumPrizes(view,key);
            bool claimed=grand?progress.albumPrize:(progress.sets&(1<<key))!=0;
            string text=claimed?"Already collected":grand?"Collect all 54 cards":"Collect all 9 cards in this set";
            ProfileText(view,"Requirement",text,.02f,.635f,.98f,.74f,21).color=Color.white;
            if(grand)game.StartCoroutine(FadeGrandReward(view));
        }
        IEnumerator FadeGrandReward(RectTransform view)
        {
            var group=view.gameObject.AddComponent<CanvasGroup>();
            for(float t=0;t<1.5f;t+=Time.unscaledDeltaTime)
            {
                if(!view || !view.gameObject.activeInHierarchy)yield break;
                group.alpha=Mathf.Clamp01(Mathf.Min(t/.2f,(1.5f-t)/.3f));
                yield return null;
            }
            CloseAlbumOverlay(view);
        }
        void ChangeSet(int delta)
        {
            if(!albumTopic || !albumTopic.gameObject.activeInHierarchy || albumOverlay || (delta!=1 && delta!=-1))return;
            pageTurns.Enqueue(delta);
            game.Audio.EventSound("Collection_Book_Flip_Page");
            if(!turningAlbum)game.StartCoroutine(TurnAlbumPages(turnGeneration));
        }
        IEnumerator TurnAlbumPages(int generation)
        {
            turningAlbum=true;
            while(pageTurns.Count>0)
            {
                int direction=pageTurns.Dequeue();
                game.MarkSetViewed(albumPage);
                albumPage=(albumPage+direction+6)%6;
                UpdateTopicTitle();
                int swapped=0;
                for(float t=0;;t+=Time.unscaledDeltaTime)
                {
                    if(generation!=turnGeneration || !albumTopic || !albumTopic.gameObject.activeInHierarchy)yield break;
                    for(int j=0;j<9;j++)
                    {
                        int diagonal=j/3+j%3;
                        // RID 12089 uses direction for the bubble only. Both grids sweep from index 0.
                        float age=t-.02f*diagonal;
                        if(age>=.1f && (swapped&(1<<j))==0)
                        {
                            BindAlbumTile(j,albumPage);
                            swapped|=1<<j;
                        }
                        float scale=age<.1f?Mathf.SmoothStep(1,.7099075f,age/.1f):
                            Mathf.SmoothStep(.2900925f,1,(age-.1f)/.1f);
                        albumTiles[j].localScale=Vector3.one*scale;
                    }
                    if(t>=.28f)break;
                    yield return null;
                }
            }
            turningAlbum=false;
        }

        void DrawAlbumPrizes(RectTransform panel,int key)
        {
            var entries=game.AlbumItems(key);
            for(int i=0;i<entries.Length;i++)
            {
                var entry=entries[i];
                int amount=(int)entry.value;
                float x=.03f+i*.94f/entries.Length,w=.94f/entries.Length;
                var slot=AddImageBox(panel,"Reward "+i,x+.006f,.31f,x+w-.006f,.62f,FromHex("FFF6CF"));
                var art=entry.type==15?SpecialAvatar(amount):entry.type==16?HolidayFrame(amount):FoodPrizeIcon(entry.type);
                FoodPicture(slot,"Prize",art,.075f,.32f,.925f,.92f);
                string label=entry.type==15?"Avatar":entry.type==16?"Frame":new FlowGame.Prize(entry.type,amount).ToString();
                ProfileText(slot,"Amount",label,.02f,.025f,.98f,.33f,20);
            }
        }

        RectTransform albumRewardPanel;
        LiveProgress albumRewardOwner;
        int albumRewardKey,albumRewardSeason;
        bool AlbumRewardVisible()=>albumRewardPanel && albumRewardPanel.gameObject.activeInHierarchy &&
            progress==albumRewardOwner && progress.dropSeasonId==albumRewardSeason &&
            game.NextAlbumReward()==albumRewardKey;

        static readonly AnimationCurve AlbumPop=new AnimationCurve(new Keyframe(0,0,0,4.7016f),
            new Keyframe(.5801f,1.1f,0,0),new Keyframe(1,1,0,0));
        static readonly AnimationCurve AlbumSine=new AnimationCurve(new Keyframe(0,0,1.5708f,1.5708f),
            new Keyframe(.5f,.7071f,1.1107f,1.1107f),new Keyframe(1,1,0,0));
        static readonly AnimationCurve AlbumSettle=new AnimationCurve(new Keyframe(0,0,0,0),
            new Keyframe(.5f,.5f,1.5708f,1.5708f),new Keyframe(1,1,0,0));

        RectTransform claimingAlbum;
        Action<float> sampleClaim;
        IEnumerator RunAlbumClaim(RectTransform panel,Action<float> sample)
        {
            for(float t=0;sampleClaim==sample;t+=Time.unscaledDeltaTime)
            {
                if(!panel || panel!=albumRewardPanel || !panel.gameObject.activeInHierarchy)
                {
                    sampleClaim=null;
                    yield break;
                }
                sample(t);
                yield return null;
            }
        }

        // FinalRewardPopupConfig, RID 11891. Commit only after the last shrink and pause.
        void PlayRewardItemClaimAnimation(RectTransform panel,int count,Action finish)
        {
            claimingAlbum=panel;
            var slots=new Transform[count];
            var sparkles=new RectTransform[count];
            var cover=NewRect("ClaimCover",panel);
            Stretch(cover);
            var group=cover.gameObject.AddComponent<CanvasGroup>();
            group.interactable=false;
            for(int i=0;i<count;i++)
            {
                slots[i]=panel.Find("Reward "+i);
                ((RectTransform)slots[i]).anchoredPosition=Vector2.zero;
                slots[i].localScale=Vector3.one;
            }
            for(int i=panel.childCount-1;i>=0;i--)
            {
                var node=panel.GetChild(i);
                if(node!=cover && Array.IndexOf(slots,node)<0)node.SetParent(cover,false);
            }
            cover.SetAsFirstSibling();
            for(int i=0;i<count;i++)
            {
                var burst=sparkles[i]=NewRect("Sparkle",panel);
                Place(burst,0,0,1,1);
                burst.position=slots[i].position;
                EventArt(burst,"Albumsparkle_round",.34f,.34f,.66f,.66f);
                for(int j=0;j<12;j++)
                    EventArt(burst,"Albumsparkle2",.45f,.45f,.55f,.55f);
            }
            var played=new bool[count];
            void Sample(float t)
            {
                if(!panel || panel!=albumRewardPanel || !panel.gameObject.activeInHierarchy)return;
                group.alpha=Mathf.Pow(1-Mathf.Clamp01(t/.06f),2);
                for(int i=0;i<count;i++)
                {
                    float dt=t-.1f-i*.1f;
                    float shrink=Mathf.Clamp01((dt-.1f)/.18f);
                    float pop=AlbumSine.Evaluate(Mathf.Clamp01(dt/.1f));
                    slots[i].localScale=Vector3.one*((1+.08f*pop)*(1-shrink*shrink*shrink));
                    if(!played[i] && shrink>=1)
                    {
                        played[i]=true;
                        game.Audio.EventSound("Disappear");
                    }
                    float p=Mathf.Clamp01((dt-.28f)/.12f);
                    var burst=sparkles[i];
                    burst.gameObject.SetActive(p>0 && p<1);
                    if(p<=0 || p>=1)continue;
                    burst.GetChild(0).localScale=Vector3.one*(1.2f*Mathf.Sin(Mathf.PI*p));
                    for(int j=1;j<burst.childCount;j++)
                    {
                        var particle=(RectTransform)burst.GetChild(j);
                        float q=Mathf.Clamp01((p-.035f*(j%4))/.89f);
                        float radius=panel.rect.width*(.07f+.025f*(j%3))*(1-(1-q)*(1-q));
                        particle.anchoredPosition=Quaternion.Euler(0,0,137.5f*j+35*i)*Vector3.up*radius;
                        particle.localRotation=Quaternion.Euler(0,0,90*q);
                        particle.localScale=Vector3.one*(1.2f*Mathf.Sin(Mathf.PI*q));
                    }
                }
                if(t<.1f*count+.28f+.12f)return;
                sampleClaim=null;
                claimingAlbum=null;
                finish();
            }
            sampleClaim=Sample;
            game.StartCoroutine(RunAlbumClaim(panel,sampleClaim));
        }

        Action<float> sampleEntrance;
        IEnumerator AlbumPrizeEntrance(RectTransform panel,int count,bool final,Button claim)
        {
            var slots=new Transform[count];
            for(int i=0;i<count;i++)slots[i]=panel.Find("Reward "+i);
            var sparks=new RectTransform[final?24:10];
            for(int i=0;i<sparks.Length;i++)
            {
                var star=EventArt(panel,"icon_star_collection_ON",.465f,.43f,.535f,.50f);
                star.raycastTarget=false;
                sparks[i]=star.rectTransform;
            }
            float end=Mathf.Max(final?1.5f:1,.4f+.1f*count);
            var caption=panel.Find("Completed");
            var tap=claim.gameObject.AddComponent<CanvasGroup>();
            float delay=.35f+.05f*(count-1)+.04f;
            end=Mathf.Max(end,delay+.24f);
            bool sounded=false;
            void Sample(float t)
            {
                caption.localScale=Vector3.one*AlbumPop.Evaluate(Mathf.Clamp01(t/.22f));
                float show=Mathf.Clamp01((t-delay)/.24f);
                tap.alpha=AlbumSine.Evaluate(Mathf.Clamp01((t-delay)/.2f));
                tap.transform.localScale=Vector3.one*(1-.08f*Mathf.Pow(1-show,3));
                claim.interactable=show>=1;
                if(!sounded && t>=(final?.04f:0))
                {
                    sounded=true;
                    game.Audio.EventSound(final?"AlbumComplete_GrandCollection":"AlbumComplete_SetCollection");
                }
                for(int i=0;i<count;i++)
                {
                    float dt=t-.05f*i;
                    float p=1-Mathf.Pow(1-Mathf.Clamp01(dt/.25f),3);
                    ((RectTransform)slots[i]).anchoredPosition=Vector2.up*(panel.rect.width*.12f*(1-p));
                    slots[i].localScale=Vector3.one*(1.08f*p-.08f*AlbumSettle.Evaluate(Mathf.Clamp01((dt-.25f)/.1f)));
                }
                for(int i=0;i<sparks.Length;i++)
                {
                    float angle=i*2.4f,p=Mathf.Clamp01((t/end-i%3*.08f)/.84f);
                    sparks[i].anchoredPosition=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*panel.rect.width*(.1f+.65f*p);
                    sparks[i].localScale=Vector3.one*Mathf.Sin(Mathf.PI*p);
                    sparks[i].localRotation=Quaternion.Euler(0,0,360*p);
                }
            }
            sampleEntrance=Sample;
            for(float t=0;t<end;t+=Time.unscaledDeltaTime)
            {
                if(!panel || panel==claimingAlbum || panel!=albumRewardPanel || !panel.gameObject.activeInHierarchy)yield break;
                Sample(t);
                yield return null;
            }
            if(!panel || panel==claimingAlbum || panel!=albumRewardPanel)yield break;
            Sample(end);
            sampleEntrance=null;
            foreach(var slot in slots)slot.localScale=Vector3.one;
            foreach(var star in sparks)UnityEngine.Object.Destroy(star.gameObject);
        }

        void ShowAlbumReward(int key)
        {
            bool final=key==FlowGame.FinalAlbumReward;
            var owner=progress;
            int season=owner.dropSeasonId;
            var panel=NewRect(final?"CardCollectionFinalRewardPopup":"CardCollectionTopicRewardPopup",eventSheet);
            Stretch(panel);
            albumRewardPanel=panel;
            albumRewardOwner=owner;
            albumRewardKey=key;
            albumRewardSeason=season;
            eventsPanel.Find("Title").GetComponent<Text>().text=final?"Album reward":"Set reward";
            ProfileText(panel,"Completed",final?"Album complete!":collectionNames[key]+" complete!",.03f,.74f,.97f,.9f,34);
            ProfileText(panel,"Progress",final?"54 / 54 cards":"9 / 9 cards",.05f,.64f,.95f,.75f,23);
            DrawAlbumPrizes(panel,key);
            Button claim=null;
            bool busy=false;
            void Finish()
            {
                if(owner==progress && season==progress.dropSeasonId && AlbumRewardVisible() &&
                    (final?game.ClaimFinalAlbum():game.ClaimAlbum(key)))
                    game.Audio.EventSound("ui_reward");
                albumRewardPanel=null;
                ContinueAlbumQueue();
            }
            claim=AddHomeControl(panel,"Claim album reward",null,"Claim",.23f,.11f,.77f,.28f,HomeTone.Lime,()=>{
                if(busy || !claim || !claim.interactable || !panel || panel!=albumRewardPanel || !panel.gameObject.activeInHierarchy)return;
                busy=true;
                if(final)PlayRewardItemClaimAnimation(panel,game.AlbumItems(key).Length,Finish);
                else Finish();
            });
            game.StartCoroutine(AlbumPrizeEntrance(panel,game.AlbumItems(key).Length,final,claim));
        }

        void AlbumView()
        {
            if(progress.pendingDraws?.Count>0)
            {
                var receipt=progress.pendingDraws[0];
                int id=receipt.cards[0];
                albumPage=id/9;
                game.StartCoroutine(PackReveal(id,0,receipt,true));
                return;
            }
            if(progress.revealingPack || progress.packs>0)
            {
                int last=game.OpenEventPack();
                if(last>=0)
                {
                    albumPage=last/9;
                    game.StartCoroutine(PackReveal(last,0,game.OpenedPack));
                    return;
                }
            }
            int reward=game.NextAlbumReward();
            if(reward>=0)
            {
                ShowAlbumReward(reward);
                return;
            }
            waitingAlbumShow=!progress.albumTutorial;
            AlbumOverview();
        }
        RectTransform spinNotice;
        void ShowSpinMessage(string message)
        {
            if(spinNotice)UnityEngine.Object.Destroy(spinNotice.gameObject);
            spinNotice=AddImageBox(spinSheet,"Spin notice",.055f,.39f,.945f,.49f,new Color(.10f,.06f,.14f,.95f));
            spinNotice.GetComponent<Image>().raycastTarget=false;
            var label=ProfileText(spinNotice,"Message",message,.03f,.04f,.97f,.96f,25);
            label.color=Color.white;
            label.raycastTarget=false;
            game.StartCoroutine(HideSpinNotice(spinNotice));
        }
        IEnumerator HideSpinNotice(RectTransform notice)
        {
            yield return new WaitForSecondsRealtime(1.5f);
            if(notice)UnityEngine.Object.Destroy(notice.gameObject);
        }

        void SpinView()
        {
            displayedPool=progress.spinPool;
            if(game.ReadSpinPopup(out var pending,out _,true) && pending.rewardPoolChanged)
            {
                int previous=Array.FindIndex(game.Schedule.spin.pools,p=>p.id==pending.rewardPoolId);
                if(previous>=0)displayedPool=previous;
            }
            var visualPool=game.Schedule.spin.pools[displayedPool];
            bool bonus=visualPool.repeat!=0;
            spinTopic=spinCheck=spinDescription=spinLoop=null;
            spinProgress=null;
            spinLoopAlpha=null;
            spinSheet=NewRect("Christmas Spin",eventsArea);
            var fit=spinSheet.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio=1064f/1800;
            // Coordinates in level1, relative to the SpinFrame center.
            RectTransform Box(string label,float x,float y,float w,float h)
            {
                var box=NewRect(label,spinSheet);
                Place(box,.5f+(x-w/2)/1064,.5f+(y-h/2)/1800,.5f+(x+w/2)/1064,.5f+(y+h/2)/1800);
                return box;
            }
            void Art(string sprite,float x,float y,float w,float h)
                =>EventArt(Box(sprite,x,y,w,h),sprite,0,0,1,1);
            Art(bonus?"popup_bonus":"popup_set",0,0,1024,1328);
            themeFlash=AddImage(Box("ThemeFlash",0,0,1024,1328),"Flash",Color.clear,false);
            Stretch(themeFlash.rectTransform);
            themeFlash.raycastTarget=false;
            Art("image_snow",0,595,1064,271);
            Art("title_Halloween_spin",-5.545f,766,810,166);
            if(bonus)
            {
                spinLoop=Box("Loop",0,580.5855f,790,188);
                EventArt(spinLoop,"ribbon_bonus_More_Rewards",0,0,1,1);
                spinLoopAlpha=spinLoop.gameObject.AddComponent<CanvasGroup>();
            }
            else
            {
                spinDescription=Box("DescFrame",14,563,731,140);
                EventArt(spinDescription,"ribbon_set",0,0,1,1);
                spinTopic=Box("TopicIcon",-384,551.6f,169.3f,171.7f);
                EventArt(spinTopic,"bg_slot_album_0"+(4+displayedPool),0,0,1,1);
                spinCheck=Box("TopicCheck",-381,555.6f,77,71);
                EventArt(spinCheck,"icon_check_green",0,0,1,1);
                spinCheck.gameObject.SetActive(false);
                spinProgress=ProfileText(Box("Progress",139,580,200,80),"Received",progress.spins+"/12",0,0,1,1,29);
                spinProgress.color=FromHex("0AC300");
            }
            var close=Box("Close",454.9f,548,134,138);
            AddIconButton(close,"Close",EventSprite("bt_close"),0,0,1,1,()=>{
                if(spinResult<0 && queuedRefresh==null)ShowEvents(EventPage.Home);
            });
            spinRotor=Box("SpinLayout",0,-7,915,921);
            EventArt(spinRotor,bonus?"effect_circle_bonus":"effect_circle_set",.1115f,.075f,.8885f,.847f);
            var hub=NewRect("Mascot",spinRotor);
            Place(hub,0,0,1,1);
            hub.gameObject.AddComponent<FlowSpinMesh>().Play(true);
            var entries=visualPool.entries;
            spinFrames=new Image[entries.Length];
            spinFlashes=new Image[entries.Length];
            spinTimes=new float[entries.Length];
            for(int i=0;i<entries.Length;i++)
            {
                var point=SpinCenters[i];
                float x=point.x/915,y=1-point.y/921;
                bool corner=i%3==0;
                string suffix=corner?"02":"01";
                var round=NewRect("SpinItem "+(i+1),spinRotor);
                Place(round,x-112.5f/915,y-112.5f/921,x+112.5f/915,y+112.5f/921);
                EventArt(round,(bonus?"slot_spin_bonus_":"slot_spin_set_")+suffix,-.1f,-.109f,1.1f,1.109f);
                spinFrames[i]=EventArt(round,"slot_spin_effect_"+suffix,-1f/6,-1f/6,7f/6,7f/6);
                if(corner)EventArt(round,"effect_light_spin_01",-.078f,-.078f,1.078f,1.078f);
                var prize=entries[i];
                if(prize.type==52) EventArt(round,"Card"+prize.card,.082f,.082f,.918f,.918f);
                else
                {
                    FoodPicture(round,"Prize",FoodPrizeIcon(prize.type),.16f,.31f,.84f,.92f);
                    ProfileText(round,"Amount",prize.amount.ToString(),0,.10f,1,.38f,16);
                }
                if(displayedPool!=progress.spinPool || (progress.spinMask&(1<<i))!=0 || prize.enabled==0)
                    EventArt(round,"slot_spin_white_mask_"+suffix,-.1f,-.109f,1.1f,1.109f).color=new Color(0,0,0,200f/255);
                spinFlashes[i]=EventArt(round,"slot_spin_white_mask_"+suffix,-.122f,-.122f,1.122f,1.122f);
                spinTimes[i]=float.NegativeInfinity;
                spinFrames[i].color=spinFlashes[i].color=Color.clear;
            }
            Art("slot_text_01",0,-554,331,88);
            tokenTarget=Box("TokenIcon",-138.3f,-557.4f,150,150);
            EventArt(tokenTarget,"currency_ticket_spin",0,0,1,1);
            spinBalance=ProfileText(Box("Balance",26,-554,200,70),"Tickets",progress.tokens.ToString(),0,0,1,1,28);
            spinBalance.color=Color.white;
            var receipt=Box("Reward",0,-177,415,82);
            EventArt(receipt,"slot_text_01",0,0,1,1).preserveAspect=false;
            spinLabel=ProfileText(receipt,"Result","",.03f,0,.97f,1,20);
            receipt.gameObject.SetActive(false);
            spinLabel.color=Color.white;
            ProfileShadow(spinLabel,2,.95f);
            bool ready=progress.tokens>=game.SpinPrice;
            var button=Box("Spin",0,-793,366.29f,148.88f);
            var face=EventArt(button,ready?"bt_green_01":"bt_gray_4",0,0,1,1);
            face.preserveAspect=false;
            face.raycastTarget=true;
            var title=ProfileText(button,"Spin","Spin",.04f,.15f,.45f,.9f,27);
            var price=ProfileText(button,"Price",game.SpinPrice.ToString(),.62f,.15f,.97f,.9f,26);
            title.color=price.color=Color.white;
            ProfileShadow(title,2);
            ProfileShadow(price,2);
            EventArt(button,"currency_ticket_spin",.41f,.17f,.64f,.86f);
            AddPressButton(face,()=>{
                if(spinResult>=0 || !float.IsNegativeInfinity(refreshAt))return;

                if(!game.CanCollect)
                {
                    ShowSpinMessage("Internet connection is required to spin.");
                    return;
                }
                if(progress.tokens<game.SpinPrice)
                {
                    ShowSpinMessage("Not enough tickets to spin");
                    return;
                }
                if(spinNotice)UnityEngine.Object.Destroy(spinNotice.gameObject);
                int before=progress.tokens;
                spinResult=game.SpinEvent(Guid.NewGuid().ToString("N"),amount=>spinBalance.text=amount.ToString());
                if(spinResult<0)
                {
                    spinBalance.text=progress.tokens.ToString();
                    face.sprite=EventSprite(progress.tokens>=game.SpinPrice?"bt_green_01":"bt_gray_4");
                    ShowSpinMessage(progress.tokens<before?"Reward failed. Tickets spent.":"Spin unavailable");
                    return;
                }
                BeginSpinPath(entries,progress.spinHistory[progress.spinHistory.Count-1],Time.time);
            });
        }
        static readonly string[] SurveyCountries = { "US", "KR", "JP", "DE", "FR", "ES", "PT", "RU" };

        void OfferView()
        {
            string[] names={
                "Starter Pack  $1.99  (was $9.4) • 2,000g + 30m ♥ + 30m 2×",
                "No Ads Pack  $9.99  (was $22) • No Ads + 2,000g + boosters",
                "Speed Up Pack  $7.99 / $19.99 • 7d / 30d Unlimited 2×",
                "Thanksgiving Feast  $9.99–$19.99 • Pack 1 / Pack 2 / All",
                "Player Survey (Lv 50 • US) • Open Survey → +1,000 gold",
                "Collection Kit  $11.99",
                "Pick One Reward  $2.99–$7.99"
            };
            string[] icons={"Starter","NoAds","Speed","Feast","Rush","Pack","Ticket"};
            string[] spineBases={"Flow/Events/OfferStarter","Flow/Events/OfferNoAds","Flow/Events/OfferSpeedUp","Flow/Events/OfferThanksgiving",null,null,null};
            string[] spineClips={"Idle","Idle","idle","Idle",null,null,null};
            float[] spineWidths={160f,160f,190f,180f,0,0,0};
            for(int i=0;i<names.Length;i++)
            {
                int k=i;
                float y=.79f-.108f*i;
                if(spineBases[i]!=null && Resources.Load<TextAsset>(spineBases[i]+spineClips[i])!=null)
                {
                    var holder=NewRect("OfferSpine "+i,eventSheet);
                    Place(holder,.02f,y,.18f,y+.102f);
                    holder.gameObject.AddComponent<FlowSpinMesh>().Clip(spineBases[i],spineClips[i],spineWidths[i]);
                }
                else EventArt(eventSheet,icons[i],.02f,y,.18f,y+.102f);
                string label=names[i];
                if(i>=5)label+="\n"+(game.OfferDeadline(i)==0?(i==5?"Set 3: 6 cards":"Finish sets 1-3"):Remaining(game.OfferDeadline(i)));
                else if(i==0 || i==1)label+="\n6h timer: "+Remaining(game.OfferDeadline(i));
                else if(i==2)label+="\nv"+(game.ActiveSpeedUpConfig?.versionPack??1)+" • "+Remaining(game.OfferDeadline(i));
                else if(i==3 && progress.thanksgivingMask!=0 && (progress.thanksgivingMask&4)==0)
                    label+="\n"+((progress.thanksgivingMask&1)!=0?"Pack 1 done (All locked)":"Pack 2 done (All locked)");
                else if(i==4)
                    label+="\n"+(FlowGame.SurveyRewardClaimed?"Claimed (+1,000 gold)":FlowGame.IsOpenSurvey?"Opened (pending reward)":"Tally link ("+game.SurveyCountryCode+")");
                ProfileText(eventSheet,"Bundle",label,.2f,y,.7f,y+.102f,14,TextAnchor.MiddleLeft);
                bool claimed=i==4 ? (FlowGame.SurveyRewardClaimed || (progress.offers&16)!=0) : (progress.offers&(1<<i))!=0;
                bool freebies=i==5 && claimed && (progress.offers&384)!=384;
                bool partialTg=i==3 && (progress.thanksgivingMask&4)==0;
                Nav(i>=5 && !game.TestMode?"View":freebies?"Free":claimed?"Done":"Open",.71f,y,.97f,y+.098f,()=>{
                    ChooseOffer(k);
                },(!claimed || freebies || partialTg) && (i<5||game.CanCollect) && (i==4 || FlowGame.EventNow<game.OfferDeadline(i)));
            }
            if(game.TestMode)
            {
                Nav("Shop & Fail Offers",.02f,.004f,.52f,.102f,PreviewShopCatalog);
                Nav("Card Packs",.54f,.004f,.98f,.102f,PreviewCardShop,game.CanCollect);
            }
            else ProfileText(eventSheet,"Sandbox","Preview only • No payment",.28f,0,1,.102f,18);
        }

        // Exact 0.68 ShopHomePopup (RID 14198) & ShopGameplay.OpenShopAt (RID 10763) / CheckShowOffers (RID 10767).
        internal void CloseShopPopup()
        {
            if (shopOverlay != null)
            {
                shopOverlay.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(shopOverlay.gameObject);
                shopOverlay = null;
            }
        }

        internal void OpenShopPopup(bool inGameplay = false, string scrollTarget = null)
        {
            CloseShopPopup();
            shopOverlay = NewRect(inGameplay ? "ShopGameplay" : "ShopHomePopup", contentArea);
            Stretch(shopOverlay);
            var dim = AddImage(shopOverlay, "Dim", new Color(.08f, .05f, .12f, .76f), false);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var area = NewRect("ShopArea", shopOverlay);
            Place(area, .04f, .06f, .96f, .94f);
            var frame = RewardFrame(area, inGameplay ? "Gameplay Shop" : "Shop", inGameplay ? "Mini Shop" : "Shop");
            AddIconButton(frame, "Close Shop", closeIcon, .85f, .86f, .99f, .99f, CloseShopPopup);

            if (Resources.Load<TextAsset>("Flow/Events/FxMiniShopidle_2") != null)
            {
                var fx = NewRect("MiniShopFx", frame);
                Place(fx, .14f, .78f, .86f, .91f);
                fx.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/FxMiniShop", "idle_2", 720f);
            }

            var viewport = AddImage(frame, "ShopViewport", FromHex("E9DEC5"));
            Place(viewport.rectTransform, .04f, .06f, .96f, .82f);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 45;

            long now = FlowGame.EventNow;
            bool showStarter = game.ShouldShowShopStarterOffer(now);
            bool showNoAds = !game.IsRemoveAds;
            int rowCount = 1 + (showNoAds ? 1 : 0) + FlowGame.ShopBundles068.Length + FlowGame.CoinPacks068.Length;
            var list = NewRect("ShopContent", viewport.transform);
            list.pivot = Vector2.up;
            scroll.content = list;
            float visibleRows = 5.2f;
            float contentH = Math.Max(1f, rowCount / visibleRows);
            Place(list, 0, 1f - contentH, 1, 1);

            int row = 0;
            void AddRow(string title, string sub, string artKey, string priceText, bool enabled, Action onBuy)
            {
                float top = 1f - row / (float)rowCount;
                float bot = 1f - (row + .92f) / (float)rowCount;
                row++;
                var card = AddImageBox(list, "Row " + row, .015f, bot, .985f, top, FromHex("FFF6CF"));
                var sp = !string.IsNullOrEmpty(artKey) ? EventSprite(artKey) : null;
                if (sp != null) EventArt(card, artKey, .02f, .08f, .19f, .92f);
                else AddIcon(card, "coin", .02f, .14f, .17f, .86f);
                ProfileText(card, "Info", title + "\n" + sub, .20f, .04f, .71f, .96f, 14, TextAnchor.MiddleLeft);
                var btn = AddHomeControl(card, "Buy " + row, null, priceText, .72f, .12f, .975f, .88f,
                    enabled ? HomeTone.Lime : HomeTone.White, () =>
                    {
                        if (!enabled) return;
                        onBuy();
                        game.Audio.EventSound("ui_ShowReward");
                        RefreshGold();
                        if (inGameplay && revivePage != null && revivePage.gameObject.activeInHierarchy) ShowReviveOffer();
                        OpenShopPopup(inGameplay, scrollTarget);
                    });
                btn.interactable = enabled;
            }

            // RID 10767 ShopGameplay.CheckShowOffers: StarterPack (if active) takes priority over FailOffer.
            if (showStarter)
            {
                AddRow($"Starter Pack  (was $9.4) • {Remaining(progress.starterCdEnd)}",
                    FlowGame.OfferPackLabel(0, 0), "OfferStarterBanner", "$1.99", game.TestMode, () => game.PreviewOffer(0, 0));
            }
            else if (game.CurrentFailOffer is var failPack && failPack != null)
            {
                AddRow($"Fail Offer {progress.currFailOffer + 1}/5: {failPack.Name}",
                    failPack.Summary, failPack.ArtKey, failPack.Price, game.TestMode, () => game.PreviewFailOffer());
            }
            else
            {
                AddRow("Special Offers Complete", "All 5 progressive Fail Offers purchased", "ShopFailOffer4", "Done", false, () => { });
            }

            if (showNoAds)
                AddRow("No Ads Pack  (was $22)", FlowGame.OfferPackLabel(1, 0), "OfferNoAdsBanner", "$9.99", game.TestMode, () => game.PreviewOffer(1, 0));

            for (int i = 0; i < FlowGame.ShopBundles068.Length; i++)
            {
                int idx = i;
                var b = FlowGame.ShopBundles068[i];
                AddRow($"{b.Name}  (was {b.FakePrice})", b.Summary, b.ArtKey, b.Price, game.TestMode, () => game.PreviewShopBundle(idx));
            }

            int coinsStartRow = row;
            for (int i = 0; i < FlowGame.CoinPacks068.Length; i++)
            {
                int idx = i;
                var c = FlowGame.CoinPacks068[i];
                AddRow(c.Name, c.Summary + "  •  " + c.Sku, c.ArtKey, c.Price, game.TestMode, () => game.PreviewCoinPack(idx));
            }

            if (string.Equals(scrollTarget, "coins", StringComparison.OrdinalIgnoreCase))
                scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - coinsStartRow / (float)Math.Max(1, rowCount - 2));
            else
                scroll.verticalNormalizedPosition = 1f;

            shopOverlay.SetAsLastSibling();
        }

        void PreviewShopCatalog()
        {
            foreach(Transform child in eventSheet)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
            Caption("0.68 Shop: Starter / Fail Offer, Bundles & Coins",.90f,.99f,20);
            var viewport = AddImage(eventSheet, "Shop viewport", FromHex("E9DEC5"));
            Place(viewport.rectTransform, .02f, .12f, .98f, .89f);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 45;

            int rowCount = 1 + FlowGame.ShopBundles068.Length + FlowGame.CoinPacks068.Length;
            var list = NewRect("Shop list", viewport.transform);
            list.pivot = Vector2.up;
            scroll.content = list;
            float visibleRows = 5.4f;
            float contentH = Math.Max(1f, rowCount / visibleRows);
            Place(list, 0, 1f - contentH, 1, 1);

            int row = 0;
            void AddShopRow(string title, string sub, string artKey, string priceText, bool enabled, Action onBuy)
            {
                float top = 1f - row / (float)rowCount;
                float bot = 1f - (row + .92f) / (float)rowCount;
                row++;
                var card = AddImageBox(list, "ShopRow " + row, .015f, bot, .985f, top, FromHex("FFF6CF"));
                var sp = !string.IsNullOrEmpty(artKey) ? EventSprite(artKey) : null;
                if (sp != null) EventArt(card, artKey, .02f, .08f, .19f, .92f);
                else AddIcon(card, "coin", .02f, .14f, .17f, .86f);
                ProfileText(card, "Title", title + "\n" + sub, .20f, .04f, .71f, .96f, 14, TextAnchor.MiddleLeft);
                Nav(priceText, .72f, .12f, .975f, .88f, () => { onBuy(); RefreshGold(); PreviewShopCatalog(); }, enabled);
            }

            // 1. Starter Pack priority if active, else Active Progressive Fail Offer (RID 10767)
            if (game.ShouldShowShopStarterOffer(FlowGame.EventNow))
            {
                AddShopRow($"Starter Pack  (was $9.4) • {Remaining(progress.starterCdEnd)}",
                    FlowGame.OfferPackLabel(0, 0), "OfferStarterBanner", "$1.99", game.TestMode, () => game.PreviewOffer(0, 0));
            }
            else if (game.CurrentFailOffer is var failPack && failPack != null)
            {
                AddShopRow(
                    $"Fail Offer Tier {progress.currFailOffer + 1}/5: {failPack.Name}",
                    failPack.Summary,
                    failPack.ArtKey,
                    failPack.Price,
                    game.TestMode,
                    () => game.PreviewFailOffer());
            }
            else
            {
                AddShopRow("Fail Offers (5/5 Complete)", "All progressive fail tiers purchased", "ShopFailOffer4", "Done", false, () => { });
            }

            // 2. 3 Shop Bundles with Fake Prices (Mini $18→$14.99, Value $45→$29.99, Mega $127→$59.99)
            for (int i = 0; i < FlowGame.ShopBundles068.Length; i++)
            {
                int idx = i;
                var b = FlowGame.ShopBundles068[i];
                AddShopRow(
                    $"{b.Name}  (was {b.FakePrice})",
                    b.Summary,
                    b.ArtKey,
                    b.Price,
                    game.TestMode,
                    () => game.PreviewShopBundle(idx));
            }

            // 3. 6 Coin Packs with exact 0.68 CoinPack1..6 artwork
            for (int i = 0; i < FlowGame.CoinPacks068.Length; i++)
            {
                int idx = i;
                var c = FlowGame.CoinPacks068[i];
                AddShopRow(
                    c.Name,
                    c.Summary + "  •  " + c.Sku,
                    c.ArtKey,
                    c.Price,
                    game.TestMode,
                    () => game.PreviewCoinPack(idx));
            }

            Nav("Pending IAP Test", .02f, .005f, .49f, .105f, () =>
            {
                game.QaQueuePendingIap();
                CloseFeatures();
                ShowPendingEvent();
            }, game.TestMode);
            Nav("Back to Offers", .51f, .005f, .98f, .105f, () => ShowEvents(EventPage.Offers));
        }

        void PreviewCardShop()=>PreviewCardShop(false);
        void PreviewCardShop(bool album)
        {
            foreach(Transform child in eventSheet)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
            Caption("Card packs",.76f,.92f);
            var status=ProfileText(eventSheet,"Shop status",game.TestMode?"Test only. No payment.":
                game.AlbumOnline?"Select a pack":"Purchases unavailable",.02f,.65f,.98f,.76f,19);
            bool waiting=false;
            async void Request(int key,string price)
            {
                if(waiting || !status || !status.gameObject.activeInHierarchy)return;
                waiting=true;
                status.text="Connecting...";
                bool applied=await game.SyncAlbum(key,price);
                waiting=false;
                if(!status || !status.gameObject.activeInHierarchy)return;
                if(applied)ShowEvents(EventPage.Cards);
                else status.text="Not confirmed. Check purchases with Sync.";
            }
            if(game.AlbumOnline)Nav("Sync",.3f,.005f,.7f,.095f,()=>Request(0,null));
            for(int i=0;i<game.AlbumProducts.Count;i++)
            {
                var product=game.AlbumProducts[i];
                int key=product.productKey;
                float y=.47f-.20f*(i/2),x=.045f+.47f*(i%2);
                string label=product.id.Replace("Pack","")+" ("+product.ruleIds.Length+" cards)";
                FoodPicture(eventSheet,"Pack",AlbumPackSkin(product.id),x+.14f,y+.10f,x+.30f,y+.19f);
                string price=game.AlbumPrice(key);
                Nav(price==null?label:label+"  "+price,x,y,x+.44f,y+.10f,()=>{
                    if(price!=null)Request(key,price);
                    else if(game.PreviewCardProduct(key))ShowEvents(EventPage.Cards);
                },price!=null || game.TestMode && game.CanCollect);
            }
            Nav("Back",.26f,.1f,.74f,.24f,()=>ShowEvents(album?EventPage.Cards:EventPage.Offers));
        }
        void ChooseOffer(int index)
        {
            foreach(Transform child in eventSheet)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
            activeOfferIndex = index;
            activeOfferClock = null;
            void Take(int choice)
            {
                activeOfferIndex = -1;
                activeOfferClock = null;
                game.PreviewOffer(index,choice);
                ShowEvents(EventPage.Offers);
            }
            if(index>=5)
            {
                bool kit=index==5,paid=(progress.offers&32)!=0;
                Caption(kit?"Collection kit":"Pick one reward",.85f,.96f);
                string offerSpine = kit ? "Flow/Events/PopupKit" : "Flow/Events/PopupPickOne";
                string offerClip = kit ? "2_idle" : "Idle";
                if (Resources.Load<TextAsset>(offerSpine + offerClip) != null)
                {
                    var artBox = NewRect("Album offer spine", eventSheet);
                    Place(artBox, .22f, .62f, .78f, .86f);
                    artBox.gameObject.AddComponent<FlowSpinMesh>().Clip(offerSpine, offerClip, kit ? 1050f : 900f);
                }
                Caption(game.TestMode?"TestMode preview • No charge.":"Offer unavailable",.54f,.62f,16);
                int count=kit?(paid?2:1):3;
                for(int i=1;i<=count;i++)
                {
                    int choice=kit && !paid?0:i;
                    int key=kit?(paid?i:30):30+i;
                    float y=.53f-.13f*i;
                    bool taken=kit && paid && (progress.offers&(1<<(6+i)))!=0;
                    ProfileText(eventSheet,"Contents",game.CardOfferLabel(key),.025f,y,.73f,y+.125f,15,TextAnchor.MiddleLeft);
                    Nav(taken?"Done":!game.TestMode?"Offline":kit && paid?"Free":"Test",.74f,y+.01f,.98f,y+.115f,()=>Take(choice),!taken && game.TestMode);
                }
                Nav("Cancel",.24f,.015f,.76f,.115f,()=>ShowEvents(EventPage.Offers));
                return;
            }
            if(index==1 || index==2 || index==3)
            {
                Caption(index==1?"No Ads Offer":index==2?"Speed Up Pack":"Thanksgiving Feast",.86f,.96f);
                string bannerBase = index==1 ? "Flow/Events/OfferNoAds" : index==2 ? "Flow/Events/PopupSpeedUp" : "Flow/Events/PopupThanksgiving";
                string bannerClip = index==1 ? "Idle" : index==2 ? "idle" : "Idle";
                float bannerW = index==1 ? 180f : index==2 ? 1080f : 960f;
                if (Resources.Load<TextAsset>(bannerBase + bannerClip) != null)
                {
                    var banner = NewRect("Offer banner spine", eventSheet);
                    Place(banner, .22f, .64f, .78f, .87f);
                    banner.gameObject.AddComponent<FlowSpinMesh>().Clip(bannerBase, bannerClip, bannerW);
                }
                activeOfferClock = Caption("Ends in " + Remaining(game.OfferDeadline(index)) + "  •  Lv " + game.OfferUnlockLevel(index) + "+", .56f, .64f, 15);
                if(index==1)
                {
                    ProfileText(eventSheet,"P0","$9.99 (was $22) No Ads Pack:\n"+FlowGame.OfferPackLabel(1,0),.02f,.38f,.72f,.55f,14,TextAnchor.MiddleLeft);
                    Nav("$9.99",.74f,.40f,.98f,.52f,()=>Take(0));
                    ProfileText(eventSheet,"P1","$7.99 No Ads Only:\n"+FlowGame.OfferPackLabel(1,1),.02f,.18f,.72f,.35f,14,TextAnchor.MiddleLeft);
                    Nav("$7.99",.74f,.20f,.98f,.32f,()=>Take(1));
                }
                else if(index==2)
                {
                    if (EventSprite("SpeedUp7d") != null) EventArt(eventSheet, "SpeedUp7d", .01f, .39f, .16f, .54f);
                    ProfileText(eventSheet,"S0","$7.99 SpeedUp Pack 1 (foodhunt.vgf.speed_up_1):\n"+FlowGame.OfferPackLabel(2,0),.17f,.38f,.73f,.55f,13,TextAnchor.MiddleLeft);
                    Nav("$7.99",.74f,.40f,.98f,.52f,()=>Take(0));
                    if (EventSprite("SpeedUp30d") != null) EventArt(eventSheet, "SpeedUp30d", .01f, .19f, .16f, .34f);
                    ProfileText(eventSheet,"S1","$19.99 SpeedUp Pack 2 (foodhunt.vgf.speed_up_2):\n"+FlowGame.OfferPackLabel(2,1),.17f,.18f,.73f,.35f,13,TextAnchor.MiddleLeft);
                    Nav("$19.99",.74f,.20f,.98f,.32f,()=>Take(1));
                }
                else
                {
                    bool p1=(progress.thanksgivingMask&1)!=0, p2=(progress.thanksgivingMask&2)!=0, all=!game.ThanksGivingAllAvailable;
                    ProfileText(eventSheet,"T1","$9.99 Pack 1: "+FlowGame.OfferPackLabel(3,1),.02f,.42f,.72f,.56f,13,TextAnchor.MiddleLeft);
                    Nav(p1?"Done":"$9.99",.74f,.44f,.98f,.54f,()=>Take(1),!p1 && !game.IsThanksGivingAllClaimed);
                    ProfileText(eventSheet,"T2","$14.99 Pack 2: "+FlowGame.OfferPackLabel(3,2),.02f,.27f,.72f,.41f,13,TextAnchor.MiddleLeft);
                    Nav(p2?"Done":"$14.99",.74f,.29f,.98f,.39f,()=>Take(2),!p2 && !game.IsThanksGivingAllClaimed);
                    ProfileText(eventSheet,"T3","$19.99 All Pack: Full Bundle (hides if Pack 1 or 2 bought)",.02f,.13f,.72f,.26f,13,TextAnchor.MiddleLeft);
                    Nav(all?"Locked":"$19.99",.74f,.15f,.98f,.25f,()=>Take(3),!all);
                }
                Nav("Cancel",.24f,.015f,.76f,.115f,()=>ShowEvents(EventPage.Offers));
                return;
            }
            if (index == 4)
            {
                // Exact 0.68 SurveyOfferPopup (RID 14258-14275): country-mapped Tally URL + 2.0s reward delay (+1,000 gold).
                Caption("Player Survey  (+1,000 Gold)", .86f, .96f);
                string country = game.SurveyCountryCode;
                bool isIos = Application.platform == RuntimePlatform.IPhonePlayer;
                string url = FlowGame.GetSurveyLinkByCountry(country, isIos);
                bool claimed = FlowGame.SurveyRewardClaimed;
                ProfileText(eventSheet, "SurveyGate",
                    $"EnableSurvey: {(game.IsSurveyEnabledRemote ? "ON" : "OFF")}  •  Level: {game.HighestLevelForHomeFlow}/50  •  Country: {country}",
                    .04f, .72f, .96f, .84f, 16);
                var urlBox = AddImageBox(eventSheet, "SurveyUrlBox", .04f, .55f, .96f, .70f, FromHex("FFF6CF"));
                ProfileText(urlBox, "SurveyUrl",
                    $"Target URL ({(isIos ? "iOS" : "Android")} / {country}):\n{url}", .03f, .05f, .97f, .95f, 15);
                var status = ProfileText(eventSheet, "SurveyStatus",
                    claimed ? "Reward already claimed (+1,000 gold)" :
                    FlowGame.IsOpenSurvey ? "Survey opened — claiming +1,000 gold..." :
                    "Tap Open Survey to visit the Tally form and earn 1,000 gold after 2.0s.",
                    .04f, .40f, .96f, .54f, 16);
                if (game.TestMode)
                {
                    Nav("Cycle Country (" + country + ")", .14f, .27f, .86f, .38f, () =>
                    {
                        int cur = Array.IndexOf(SurveyCountries, country);
                        string next = SurveyCountries[(cur + 1 + SurveyCountries.Length) % SurveyCountries.Length];
                        PlayerPrefs.SetString(FlowGame.SurveyCountryOverrideKey, next);
                        PlayerPrefs.Save();
                        ChooseOffer(4);
                    });
                }
                Nav(claimed ? "Claimed" : "Open Survey (+1,000 Gold)", .14f, .14f, .86f, .25f, () =>
                {
                    status.text = "Opened Tally link • Waiting 2.0s to grant +1,000 gold...";
                    game.OpenSurveyAndClaim(() =>
                    {
                        game.Audio.EventSound("ui_ShowReward");
                        RefreshGold();
                        if (eventSheet && eventSheet.gameObject.activeInHierarchy) ChooseOffer(4);
                    }, openBrowser: !game.TestMode || !game.QaSandboxActive);
                }, !claimed);
                Nav("Back", .24f, .015f, .76f, .12f, () => ShowEvents(EventPage.Offers));
                return;
            }
            Caption("Starter Pack  $1.99  (was $9.4)",.84f,.95f);
            if (Resources.Load<TextAsset>("Flow/Events/OfferStarterIdle") != null)
            {
                var st = NewRect("Starter spine", eventSheet);
                Place(st, .30f, .58f, .70f, .84f);
                st.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/OfferStarter", "Idle", 160f);
            }
            activeOfferClock = Caption("Ends in " + Remaining(game.OfferDeadline(0)), .50f, .58f, 16);
            Caption("Lv " + game.OfferUnlockLevel(0) + "+  •  " + FlowGame.OfferPackLabel(0, 0), .41f, .50f, 15);
            Nav("Confirm $1.99",.20f,.26f,.80f,.40f,()=>Take(0));
            Nav("Cancel",.24f,.08f,.76f,.22f,()=>ShowEvents(EventPage.Offers));
        }
    }
}
