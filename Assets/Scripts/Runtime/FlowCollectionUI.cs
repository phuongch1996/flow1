using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowUI
    {
        RectTransform spinRotor;
        void AlbumGuide()
        {
                Caption("Card Collection",.71f,.86f);
                EventArt(eventSheet,"Pack",.32f,.47f,.68f,.71f);
                Caption("Win levels to collect cards. Complete each set of 9 to earn rewards.",.29f,.47f,21);
                Caption("Duplicates give tickets for Lucky Spin.",.19f,.30f,17);
                Nav("View album",.27f,.05f,.78f,.18f,()=>{
                    ShowEvents(EventPage.Cards);
                });
        }
        void ShowAlbumGuide()
        {
            foreach(Transform child in eventSheet) {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
            AlbumGuide();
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
                    ProfileText(tile, "Season", "S" + seasonId, .02f, .76f, .38f, .98f, 13);
                    ProfileText(tile, "Title", card.title, .02f, .01f, .98f, .24f, 13);
                }
            }
            Nav("Back to album",.24f,.01f,.76f,.115f,()=>ShowEvents(EventPage.Cards));
        }

        void ReviewAlbumCard(int cardId)
        {
            game.Audio.EventSound("ReviewCard");
            var card = game.Schedule.cards[cardId];
            var dim = AddImageBox(eventSheet, "Card review", 0, 0, 1, 1, new Color(.08f, .05f, .14f, .88f));
            dim.GetComponent<Image>().raycastTarget = true;
            Caption(card.title + "  (" + card.stars + "★)", .76f, .88f, 26);
            EventArt(dim, "Card" + (cardId + 1), .18f, .26f, .82f, .74f);
            string dupText = "+" + game.Schedule.DuplicateTickets(cardId) + " Lucky Spin tickets per duplicate";
            var sub = ProfileText(dim, "Dup", dupText, .06f, .16f, .94f, .25f, 18);
            sub.color = Color.white;
            Nav("Close", .28f, .04f, .72f, .14f, () => UnityEngine.Object.Destroy(dim.gameObject));
        }

        void AlbumView()
        {
            if(progress.pendingDraws?.Count>0)
            {
                var receipt=progress.pendingDraws[0];
                int id=receipt.cards[0];
                albumPage=id/9;
                game.Audio.EventSound("Card_Normal_Reward");
                Caption(game.Schedule.cards[id].title,.72f,.86f);
                EventArt(eventSheet,"Card"+(id+1),.21f,.32f,.79f,.72f);
                Caption(receipt.bonuses[0]==0?"New card!":"+"+receipt.bonuses[0]+" tickets",.23f,.33f);
                Nav("Continue",.26f,.09f,.74f,.22f,()=>{
                    if(game.CompleteReveal(receipt))ContinueAlbumQueue();
                });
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
            if(!progress.albumTutorial)
            {
                AlbumGuide();
                game.AcknowledgeAlbumTutorial();
                return;
            }
            int set=albumPage;
            int amount=progress.Count(set*9,9);
            Nav("<",.03f,.81f,.19f,.91f,()=>ChangeSet(-1));
            Nav(">",.81f,.81f,.97f,.91f,()=>ChangeSet(1));
            ProfileText(eventSheet,"Set",collectionNames[set]+"   "+amount+"/9",.2f,.81f,.8f,.91f);
            for(int j=0;j<9;j++)
            {
                int id=set*9+j;
                float x=.05f+j%3*.305f,y=.623f-j/3*.176f;
                var card=game.Schedule.cards[id];
                bool has=progress.Has(id);
                var tile=AddImageBox(eventSheet,"Card "+(id+1),x,y,x+.29f,y+.164f,FromHex(has?"FFF6CF":"DBC8A6"));
                var art=EventArt(tile,"Card"+(id+1),.08f,.23f,.92f,.87f);
                if(!has) art.color=new Color(.18f,.13f,.12f,.34f);
                else
                {
                    int inspectId = id;
                    var tileImg = tile.GetComponent<Image>();
                    tileImg.raycastTarget = true;
                    AddPressButton(tileImg, () => ReviewAlbumCard(inspectId));
                }
                for(int star=0;star<card.stars;star++)
                {
                    float l=.5f+.11f*(star-card.stars*.5f);
                    EventArt(tile,"Star",l,.79f,l+.11f,.99f);
                }
                if(has && (progress.unseenCards&(1L<<id))!=0)
                    ProfileText(tile,"New","NEW",0,.56f,.4f,.79f,14);
                ProfileText(tile,"Name",has?card.title:"?",0,.01f,1,.24f,14);
            }
            game.MarkSetViewed(set);
            int trophyCount = progress.ownedAlbumCardIds?.Count ?? 0;
            string albumFooter = progress.cardReceipt ?? "Win levels for cards. Duplicates give tickets.";
            if (trophyCount > 0) albumFooter += $"  •  Archive: {trophyCount} cards";
            Caption(albumFooter,.18f,.268f,16);
            Nav("Guide",.02f,.095f,.31f,.18f,()=>ShowAlbumGuide());
            Nav("Archive ("+trophyCount+")",.33f,.095f,.66f,.18f,ShowAlbumArchive);
            bool claimed=(progress.sets&(1<<set))!=0;
            Nav(claimed?"Collected":"Claim set",.68f,.095f,.98f,.18f,()=>{
                if(game.ClaimAlbum(set)) game.Audio.EventSound("ui_reward");
                ContinueAlbumQueue();
            },amount==9 && !claimed);
            Nav("Lucky Spin",.55f,.002f,.97f,.087f,()=>ShowEvents(EventPage.Spin));
        }
        void ChangeSet(int delta)
        {
            albumPage=(albumPage+delta+6)%6;
            game.Audio.EventSound("Collection_Book_Flip_Page");
            ShowEvents(EventPage.Cards);
        }
        void SpinView()
        {
            bool bonus=game.CurrentPool.repeat!=0;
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
            Art("image_snow",0,595,1064,271);
            Art("title_Halloween_spin",-5.545f,766,810,166);
            if(bonus)Art("ribbon_bonus_More_Rewards",0,580.5855f,790,188);
            else
            {
                Art("ribbon_set",14,563,731,140);
                Art("bg_slot_album_0"+(4+progress.spinPool),-384,551.6f,169.3f,171.7f);
                ProfileText(Box("Progress",139,580,200,80),"Received",progress.spins+"/12",0,0,1,1,29).color=FromHex("0AC300");
            }
            var close=Box("Close",454.9f,548,134,138);
            AddIconButton(close,"Close",EventSprite("bt_close"),0,0,1,1,()=>{
                if(spinResult<0)ShowEvents(EventPage.Home);
            });
            spinRotor=Box("SpinLayout",0,-7,915,921);
            EventArt(spinRotor,bonus?"effect_circle_bonus":"effect_circle_set",.1115f,.075f,.8885f,.847f);
            var hub=NewRect("Mascot",spinRotor);
            Place(hub,0,0,1,1);
            hub.gameObject.AddComponent<FlowSpinMesh>().Play(true);
            var entries=game.CurrentPool.entries;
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
                if((progress.spinMask&(1<<i))!=0 || prize.enabled==0)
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

                spinResult=game.SpinEvent();
                if(spinResult<0)return;
                BeginSpinPath(entries,progress.spinHistory[progress.spinHistory.Count-1],Time.time);
            }).interactable=ready;
        }
        void OfferView()
        {
            string[] names={
                "Starter Pack ($1.99) • 2,000 gold + 30m ♥ + 30m 2×",
                "No Ads Pack ($9.99) • No Ads + 2,000g + boosters",
                "Speed Up Pack • 7d / 30d Unlimited 2× Speed",
                "Thanksgiving Feast • Pack 1 / Pack 2 / All",
                "Player Survey (Lv 50) • 1,000 gold",
                "Collection kit",
                "Pick one reward"
            };
            string[] icons={"Starter","NoAds","Speed","Feast","Rush","Pack","Ticket"};
            string[] spineBases={"Flow/Events/OfferStarter","Flow/Events/OfferNoAds","Flow/Events/OfferSpeedUp","Flow/Events/OfferThanksgiving",null,null,null};
            string[] spineClips={"Idle","Idle","idle","Idle",null,null,null};
            float[] spineWidths={160f,160f,190f,180f,0,0,0};
            for(int i=0;i<names.Length;i++)
            {
                int k=i;
                float y=.79f-.11f*i;
                if(spineBases[i]!=null && Resources.Load<TextAsset>(spineBases[i]+spineClips[i])!=null)
                {
                    var holder=NewRect("OfferSpine "+i,eventSheet);
                    Place(holder,.02f,y,.18f,y+.105f);
                    holder.gameObject.AddComponent<FlowSpinMesh>().Clip(spineBases[i],spineClips[i],spineWidths[i]);
                }
                else EventArt(eventSheet,icons[i],.02f,y,.18f,y+.105f);
                string label=names[i];
                if(i>=5)label+="\n"+(game.OfferDeadline(i)==0?(i==5?"Set 3: 6 cards":"Finish sets 1-3"):Remaining(game.OfferDeadline(i)));
                else if(i==3 && progress.thanksgivingMask!=0 && (progress.thanksgivingMask&4)==0)
                    label+="\nPartial unlocked ("+((progress.thanksgivingMask&1)!=0?"Pack 1":"Pack 2")+" done)";
                ProfileText(eventSheet,"Bundle",label,.2f,y,.7f,y+.105f,15,TextAnchor.MiddleLeft);
                bool claimed=(progress.offers&(1<<i))!=0;
                bool freebies=i==5 && claimed && (progress.offers&384)!=384;
                bool partialTg=i==3 && (progress.thanksgivingMask&4)==0;
                Nav(freebies?"Free":claimed?"Done":"Test",.71f,y,.97f,y+.102f,()=>{
                    ChooseOffer(k);
                },(!claimed || freebies || partialTg) && (i<5||game.CanCollect) && FlowGame.EventNow<game.OfferDeadline(i));
            }
            if(game.TestMode)Nav("Test card packs",.3f,.005f,.97f,.105f,PreviewCardShop,game.CanCollect);
            else ProfileText(eventSheet,"Sandbox","Preview only • No payment",.28f,0,1,.113f,18);
        }
        void PreviewCardShop()
        {
            foreach(Transform child in eventSheet)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
            Caption("Card packs",.76f,.92f);
            Caption("Test only. No payment.",.65f,.76f,19);
            for(int i=0;i<4;i++)
            {
                int key=24+i;
                float y=.49f-.15f*(i/2),x=.045f+.47f*(i%2);
                string label=new FlowGame.Prize(53+i,i+1).ToString();
                Nav(label+" ("+(i+2)+")",x,y,x+.44f,y+.14f,()=>{
                    if(game.PreviewCardProduct(key))ShowEvents(EventPage.Cards);
                },game.CanCollect);
            }
            Nav("Back",.26f,.1f,.74f,.24f,()=>ShowEvents(EventPage.Offers));
        }
        void ChooseOffer(int index)
        {
            foreach(Transform child in eventSheet)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
            void Take(int choice)
            {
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
                Caption("TestMode preview • No charge.",.54f,.62f,16);
                int count=kit?(paid?2:1):3;
                for(int i=1;i<=count;i++)
                {
                    int choice=kit && !paid?0:i;
                    int key=kit?(paid?i:30):30+i;
                    float y=.53f-.13f*i;
                    bool taken=kit && paid && (progress.offers&(1<<(6+i)))!=0;
                    ProfileText(eventSheet,"Contents",game.CardOfferLabel(key),.025f,y,.73f,y+.125f,15,TextAnchor.MiddleLeft);
                    Nav(taken?"Done":kit && paid?"Free":"Test",.74f,y+.01f,.98f,y+.115f,()=>Take(choice),!taken);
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
                Caption("TestMode preview (Lv "+game.OfferUnlockLevel(index)+"+) • No charge.",.56f,.64f,15);
                if(index==1)
                {
                    ProfileText(eventSheet,"P0","$9.99 No Ads Pack:\n"+FlowGame.OfferPackLabel(1,0),.02f,.38f,.72f,.55f,14,TextAnchor.MiddleLeft);
                    Nav("Test",.74f,.40f,.98f,.52f,()=>Take(0));
                    ProfileText(eventSheet,"P1","$7.99 No Ads Only:\n"+FlowGame.OfferPackLabel(1,1),.02f,.18f,.72f,.35f,14,TextAnchor.MiddleLeft);
                    Nav("Test",.74f,.20f,.98f,.32f,()=>Take(1));
                }
                else if(index==2)
                {
                    ProfileText(eventSheet,"S0","SpeedUp Pack 1:\n"+FlowGame.OfferPackLabel(2,0),.02f,.38f,.72f,.55f,14,TextAnchor.MiddleLeft);
                    Nav("Test",.74f,.40f,.98f,.52f,()=>Take(0));
                    ProfileText(eventSheet,"S1","SpeedUp Pack 2:\n"+FlowGame.OfferPackLabel(2,1),.02f,.18f,.72f,.35f,14,TextAnchor.MiddleLeft);
                    Nav("Test",.74f,.20f,.98f,.32f,()=>Take(1));
                }
                else
                {
                    bool p1=(progress.thanksgivingMask&1)!=0, p2=(progress.thanksgivingMask&2)!=0, all=(progress.thanksgivingMask&4)!=0;
                    ProfileText(eventSheet,"T1","$9.99 Pack 1: "+FlowGame.OfferPackLabel(3,1),.02f,.42f,.72f,.56f,13,TextAnchor.MiddleLeft);
                    Nav(p1||all?"Done":"Test",.74f,.44f,.98f,.54f,()=>Take(1),!(p1||all));
                    ProfileText(eventSheet,"T2","$14.99 Pack 2: "+FlowGame.OfferPackLabel(3,2),.02f,.27f,.72f,.41f,13,TextAnchor.MiddleLeft);
                    Nav(p2||all?"Done":"Test",.74f,.29f,.98f,.39f,()=>Take(2),!(p2||all));
                    ProfileText(eventSheet,"T3","$19.99 All Pack: Full Bundle",.02f,.13f,.72f,.26f,13,TextAnchor.MiddleLeft);
                    Nav(all||(p1&&p2)?"Done":"Test",.74f,.15f,.98f,.25f,()=>Take(3),!(all||(p1&&p2)));
                }
                Nav("Cancel",.24f,.015f,.76f,.115f,()=>ShowEvents(EventPage.Offers));
                return;
            }
            Caption(index==4?"Player Survey (+1,000 gold)":"Starter Pack ($1.99)",.84f,.95f);
            if (index == 0 && Resources.Load<TextAsset>("Flow/Events/OfferStarterIdle") != null)
            {
                var st = NewRect("Starter spine", eventSheet);
                Place(st, .30f, .58f, .70f, .84f);
                st.gameObject.AddComponent<FlowSpinMesh>().Clip("Flow/Events/OfferStarter", "Idle", 160f);
            }
            Caption(index==4?"How did you like Food Hunt? (Offline preview)":"Lv "+game.OfferUnlockLevel(0)+"+ • "+FlowGame.OfferPackLabel(0,0),.44f,.58f,16);
            if(index==4)
            {
                Nav("Great",.04f,.34f,.33f,.49f,()=>Take(1));
                Nav("Okay",.35f,.34f,.65f,.49f,()=>Take(2));
                Nav("Poor",.67f,.34f,.96f,.49f,()=>Take(3));
            }
            else Nav("Confirm",.24f,.34f,.76f,.49f,()=>Take(0));
            Nav("Cancel",.24f,.1f,.76f,.25f,()=>ShowEvents(EventPage.Offers));
        }
    }
}
