using System;
using UnityEngine;
using UnityEngine.UI;

namespace FLow
{
    public sealed partial class FlowUI
    {
        private const string ProfileNameKey = "FLow.Profile.Name";
        private const string ProfileAvatarKey = "FLow.Profile.Avatar";
        private const string ProfileFrameKey = "FLow.Profile.Frame";
        private const string ProfileColorKey = "FLow.Profile.Color";
        private const string ProfileBadgeKey = "FLow.Profile.Badge";
        private const int AvatarCount = 11;
        static Sprite holidayAvatar,thanksgivingAvatar,thanksgivingFrame,holidayFrame,holidayVip;
        static Sprite HolidayAvatar => holidayAvatar ? holidayAvatar : holidayAvatar=LoadFlowSprite("Events/bg_avatar_40_xmas");
        static Sprite ThanksgivingAvatar => thanksgivingAvatar ? thanksgivingAvatar : thanksgivingAvatar=LoadFlowSprite("Events/bg_avatar_39_thanksgiving_feast");
        static Sprite SpecialAvatar(int id) => id==25 ? ThanksgivingAvatar : HolidayAvatar;
        static Sprite HolidayFrame(int id)
        {
            if (id == 10)
                return thanksgivingFrame ? thanksgivingFrame : thanksgivingFrame = LoadFlowSprite("Events/frame_avatar_13_thanksgiving_feast");
            bool vip=id==12;
            if(vip && holidayVip)return holidayVip;
            if(!vip && holidayFrame)return holidayFrame;
            var tex=Resources.Load<Texture2D>("Flow/Events/Frame_Avatar_"+(vip?"15":"14")+"_Christmas");
            float sx=tex.width/(vip?760f:562f),sy=tex.height/512f;
            var bounds=vip?new Rect(2*sx,155*sy,347*sx,345*sy):new Rect(2*sx,192*sy,329*sx,316*sy);
            var sprite=Sprite.Create(tex,bounds,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            if(vip)holidayVip=sprite;else holidayFrame=sprite;
            return sprite;
        }
        private static readonly string[] FrameColors = { "FFCF42","54DAFF","FD80AC","85E334","B693FF","FF9253","FAFAFF","41EED1" };
        private static readonly string[] NameColors = { "5F331B","1261A5","BC305A","237344","783698","B84610","273D60","006A71" };
        private static string ProfileName => PlayerPrefs.GetString(ProfileNameKey);

        private static void EnsureProfileName()
        {
            if (!string.IsNullOrWhiteSpace(ProfileName)) return;
            // Six random bytes fit in eight characters without padding.
            string suffix = Convert.ToBase64String(Guid.NewGuid().ToByteArray(),10,6)
                .Replace('+','-').Replace('/','_');
            PlayerPrefs.SetString(ProfileNameKey,"Slime" + suffix);
            PlayerPrefs.Save();
        }
        private int ProfileAvatar {
            get {
                int id = PlayerPrefs.GetInt(ProfileAvatarKey);
                return (id == 25 || id == 26) && game.Live?.HasCosmetic(id) == true ? id : Mathf.Clamp(id, 0, 7);
            }
        }
        private int ProfileFrame {
            get {
                int id=PlayerPrefs.GetInt(ProfileFrameKey);
                return (id==10 || id==11 || id==12) && game.Live?.HasCosmetic(id)==true?id:Mathf.Clamp(id,0,7);
            }
        }
        private static int ProfileColor => Mathf.Clamp(PlayerPrefs.GetInt(ProfileColorKey),0,NameColors.Length-1);
        private int ProfileBadge => Mathf.Clamp(PlayerPrefs.GetInt(ProfileBadgeKey),0,profileBadges.Length-1);

        // Both profile sheets contain two rows of square icons, ordered from the top left.
        private static Sprite[] LoadProfileSheet(string resource)
        {
            var atlas = Resources.Load<Texture2D>("Flow/" + resource);
            int size = atlas.height / 2;
            int columns = atlas.width / size;
            var icons = new Sprite[columns * 2];
            for (int i = 0; i < icons.Length; i++)
            {
                var rect = new Rect(i % columns * size, atlas.height - (i / columns + 1) * size, size, size);
                icons[i] = Sprite.Create(atlas,rect,Vector2.one * .5f,100,0,SpriteMeshType.FullRect);
            }
            return icons;
        }

        private static Sprite[] LoadProfileBadges()
        {
            var art = LoadProfileSheet("ProfileBadges");
            // Leave most of the Battle Pass apple's outer glow outside the small badge.
            var apple = Resources.Load<Texture2D>("Flow/BattlePass/Apple");
            var crop = new Rect(.14f * apple.width,.14f * apple.height,.72f * apple.width,.72f * apple.height);
            var appleIcon = Sprite.Create(apple,crop,Vector2.one * .5f,100,0,SpriteMeshType.FullRect);
            // Indices are saved in PlayerPrefs. Keep None and the three original badges in place.
            return new Sprite[] {
                null, appleIcon, LoadFlowSprite("BattlePass/FreeChest"),
                LoadFlowSprite("BattlePass/Infinite"), LoadFlowSprite("BattlePass/Blaster"),
                LoadFlowSprite("BattlePass/Ufo"), LoadFlowSprite("GoldCoin"),
                art[0], art[1], art[2], art[3]
            };
        }

        private sealed class PortraitView
        {
            public FlowSlimeView Slime;
            public Image Rim, Badge, Holiday, Decoration;
            public FlowSpinMesh FrameSpine;
            public Sprite[] Frames;

            public void Set(int avatar, int frame, Sprite badge)
            {
                Holiday.enabled = avatar == 25 || avatar == 26;
                if(Holiday.enabled) Holiday.sprite = SpecialAvatar(avatar);
                Slime.Root.gameObject.SetActive(!Holiday.enabled);
                if(!Holiday.enabled)Slime.SetSpecies(avatar,FromHex("86E9D1"),false);
                bool specialFrame = frame==10 || frame==11 || frame==12;
                bool useSpine = specialFrame && FrameSpine != null &&
                    Resources.Load<TextAsset>("Flow/Events/Frame" + frame + "Anim") != null;
                if (FrameSpine != null)
                {
                    FrameSpine.gameObject.SetActive(useSpine);
                    if (useSpine) FrameSpine.Clip("Flow/Events/Frame" + frame, "Anim", frame == 12 ? 410f : frame == 10 ? 400f : 390f);
                }
                Decoration.enabled = specialFrame && !useSpine;
                if(specialFrame){Decoration.sprite=HolidayFrame(frame);frame=0;}
                if (Frames != null) Rim.sprite = Frames[frame];
                else if (Rim) Rim.color = FromHex(FrameColors[frame]);
                Badge.sprite = badge;
                Badge.enabled = badge != null;
            }
        }

        private PortraitView FramedAvatar(Transform parent, Sprite[] frames = null)
        {
            Image Ring(string name, string color, float inset)
            {
                var layer = AddImage(parent,name,FromHex(color),false);
                layer.sprite = FlowSlimeView.CircleSprite;
                layer.preserveAspect = true;
                Place(layer.rectTransform,inset,inset,1-inset,1-inset);
                return layer;
            }
            Image rim = null;
            if (frames != null)
            {
                rim = AddImage(parent,"Portrait frame",Color.white,false);
                var fit = rim.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectRatio = 1;
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                ProfileShadow(rim,4,.26f);
                parent = rim.transform;
            }
            else
            {
                Ring("Avatar outline","9A572A",0);
                rim = Ring("Frame color","FFCF42",.011f);
                Ring("Inner rim","FFF6D4",.045f);
                Ring("Portrait background","8DE7FF",.058f);
            }
            var slot = NewRect("Slime portrait",parent);
            if (frames != null) Place(slot,.035f,.055f,.965f,.955f);
            else Place(slot,.085f,.045f,.915f,.925f);
            // The profile frames already include a contact shadow under the Slime.
            var slime = new FlowSlimeView(slot,font,"Avatar",false,collectionPreview:true,drawShadow:frames == null);
            var special=AddImage(slot,"Christmas avatar",Color.white,false);
            special.preserveAspect=true;
            Stretch(special.rectTransform);
            var decoration=AddImage(parent,"Christmas frame",Color.white,false);
            decoration.preserveAspect=true;
            Place(decoration.rectTransform,-.04f,-.04f,1.04f,1.04f);
            FlowSpinMesh frameSpine = null;
            if (Resources.Load<TextAsset>("Flow/Events/Frame11Anim") != null)
            {
                var spineRect = NewRect("Christmas frame spine", parent);
                Place(spineRect, -.06f, -.06f, 1.06f, 1.06f);
                frameSpine = spineRect.gameObject.AddComponent<FlowSpinMesh>();
                spineRect.gameObject.SetActive(false);
            }
            var badge = AddImage(parent,"Badge",Color.white,false);
            badge.preserveAspect = true;
            Place(badge.rectTransform,.64f,0,1,.36f);
            return new PortraitView { Slime = slime, Rim = rim, Badge = badge, Frames = frames, Holiday=special, Decoration=decoration, FrameSpine=frameSpine };
        }

        private Sprite[] profileBadges;
        private void ShowSavedPortrait(PortraitView portrait) =>
            portrait.Set(ProfileAvatar,ProfileFrame,profileBadges[ProfileBadge]);

        private Text ProfileText(Transform parent,string name,string text,float x,float y,float right,float top,
            int size = 25, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var label = AddText(parent,name,text,size,FontStyle.Bold,FromHex("603519"),alignment);
            label.supportRichText = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = size;
            Place(label.rectTransform,x,y,right,top);
            return label;
        }

        private RectTransform ProfilePanel(string title,Action close,out RectTransform area)
        {
            var overlay = NewRect(title + " overlay",contentArea);
            Stretch(overlay);
            var dim = AddImage(overlay,"Backdrop",new Color(.12f,.08f,.06f,.65f),false);
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            area = NewRect(title + " area",overlay);
            Place(area,.045f,.06f,.955f,.94f);
            var panel = RewardFrame(area,title + " panel",title);
            AddIconButton(panel,"Close " + title,closeIcon,419f/492f,1f-124f/644f,1f,1f-30f/644f,close);
            featurePanels.Add(overlay);
            overlay.gameObject.SetActive(false);
            return panel;
        }

        private static void ProfileShadow(Graphic target, float depth, float alpha = .32f)
        {
            var shadow = target.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.38f,.15f,.035f,alpha);
            shadow.effectDistance = Vector2.down * depth;
        }

        private RectTransform ProfileCard(RectTransform parent, string id, float bottom, float top)
        {
            var edge = AddImageBox(parent,id,.066f,bottom,.934f,top,FromHex("CA7934"));
            ProfileShadow(edge.GetComponent<Image>(),6);
            var lip = AddImageBox(edge,"Ivory rim",0,0,1,1,FromHex("FFFBE6"));
            lip.offsetMin = new Vector2(2,3);
            lip.offsetMax = new Vector2(-2,-2);
            var face = AddImageBox(lip,"Card face",0,0,1,1,FromHex("FFE7B7"));
            face.offsetMin = new Vector2(3,2);
            face.offsetMax = new Vector2(-3,-5);
            return face;
        }

        private Action<int> BuildBadgeOptions(RectTransform parent, Sprite check, Action<int> select)
        {
            var surfaces = new Image[profileBadges.Length];
            var ticks = new Image[profileBadges.Length];
            for (int i = 0; i < profileBadges.Length; i++)
            {
                int index = i;
                // Put the ten badges first. The wider None button ends the second row.
                int slot = i == 0 ? profileBadges.Length - 1 : i - 1;
                float x = .02f + slot % 6 * .161f;
                float y = .752f - slot / 6 * .369f;
                var cell = AddHomeControl(parent,"Profile option "+i,null,i == 0 ? "None" : "",
                    x,y-.324f,i == 0 ? .976f : x+.151f,y,HomeTone.White,() =>
                    {
                        Highlight(index);
                        select(index);
                    });
                surfaces[i] = cell.GetComponent<Image>();
                ProfileShadow(surfaces[i],3,.22f);
                if (i != 0)
                {
                    var icon = AddImage(cell.transform,"Badge option",Color.white,false);
                    icon.sprite = profileBadges[i];
                    icon.preserveAspect = true;
                    Place(icon.rectTransform,.09f,.18f,.91f,.915f);
                }
                ticks[i] = AddImage(cell.transform,"Selected badge",Color.white,false);
                ticks[i].sprite = check;
                ticks[i].preserveAspect = true;
                Place(ticks[i].rectTransform,i == 0 ? .84f : .68f,0,1.025f,.31f);
            }
            void Highlight(int selected)
            {
                for (int i = 0; i < surfaces.Length; i++)
                {
                    surfaces[i].sprite = homeSkins[(int)(selected == i ? HomeTone.Lime : HomeTone.White)];
                    ticks[i].enabled = selected == i;
                }
            }
            return Highlight;
        }

        private void BuildProfile()
        {
            EnsureProfileName();
            profileBadges = LoadProfileBadges();
            var homeSlot = NewRect("Profile slot",home);
            Place(homeSlot,.035f,.05f,.245f,.19f);
            var button = AddImage(homeSlot,"Profile",Color.clear,false);
            var plate = HomeBadgeFrame(button.rectTransform,"Profile plate",roundFrame:false);
            var homeIcon = NewRect("Portrait",button.transform);
            Place(homeIcon,0,59f/210f,1,1);
            var frames = LoadProfileSheet("ProfileFrames");
            var portrait = FramedAvatar(homeIcon,frames);
            ShowSavedPortrait(portrait);
            plate.SetAsLastSibling();
            var homeName = ProfileText(plate,"Profile label",ProfileName,.035f,.02f,.965f,.98f,22);
            homeName.color = FromHex(NameColors[ProfileColor]);

            var panel = ProfilePanel("Profile",CloseFeatures,out var area);
            var info = ProfileCard(panel,"Profile info",.588f,.799f);
            var icon = NewRect("Portrait",info);
            Place(icon,.015f,.085f,.228f,.915f);
            var player = FramedAvatar(icon,frames);
            var border = AddImageBox(info,"Name frame",.244f,.225f,.756f,.775f,FromHex("E3A65C"));
            ProfileShadow(border.GetComponent<Image>(),3,.23f);
            var inset = AddImageBox(border,"Name inset",.01f,.045f,.99f,.965f,Color.white);
            var name = ProfileText(inset,"Player name","",.045f,.04f,.955f,.96f,30);
            var levelValue = BuildLevelCalendar(info);

            var picker = ProfileCard(panel,"Avatar picker",.17f,.562f);
            var tabs = new[] { "Avatar","Frame","Name","Badge" };
            var choices = new int[4];
            var tabButtons = new Button[4];
            var cells = new Button[AvatarCount];
            var models = new PortraitView[AvatarCount];
            var checks = new Image[AvatarCount];
            var check = LoadFlowSprite("BattlePass/Check");
            var swatches = new Text[AvatarCount];
            int tab = 0;
            string draft = "";
            var options = NewRect("Portrait options",picker);
            Stretch(options);
            var badgeOptions = NewRect("Badge options",picker);
            Stretch(badgeOptions);
            int OptionId(int i) => i < 8 ? i : tab == 0 ? (i == 8 ? 25 : 26) : (i + 2);
            void UpdatePortrait() => player.Set(choices[0],choices[1],profileBadges[choices[3]]);
            var showBadge = BuildBadgeOptions(badgeOptions,check,index => { choices[3] = index; UpdatePortrait(); });

            void Refresh()
            {
                name.text = draft;
                name.color = FromHex(NameColors[choices[2]]);
                UpdatePortrait();
                for (int i=0;i<tabs.Length;i++)
                    tabButtons[i].GetComponent<Image>().sprite = homeSkins[(int)(i == tab ? HomeTone.Lime : HomeTone.White)];
                options.gameObject.SetActive(tab != 3);
                badgeOptions.gameObject.SetActive(tab == 3);
                if (tab == 3)
                {
                    showBadge(choices[3]);
                    return;
                }
                for (int i=0;i<cells.Length;i++)
                {
                    int id=OptionId(i);
                    bool visible=i<8 || ((tab==0 && (i==8 || i==9)) || (tab==1 && i>=8)) && game.Live.HasCosmetic(id);
                    cells[i].gameObject.SetActive(visible);
                    if(!visible)continue;
                    var surface = cells[i].GetComponent<Image>();
                    surface.color = tab < 2 ? Color.clear : Color.white;
                    models[i].Rim.gameObject.SetActive(tab < 2);
                    if (tab < 2)
                    {
                        models[i].Set(tab == 0 ? id : choices[0],tab == 1 ? id : choices[1],null);
                        checks[i].enabled = choices[tab] == id;
                    }
                    else surface.sprite = homeSkins[(int)(choices[tab] == i ? HomeTone.Lime : HomeTone.White)];
                    swatches[i].text = tab == 2 ? "Aa" : "";
                    swatches[i].color = FromHex(NameColors[i%8]);
                }
            }

            for (int i=0;i<tabs.Length;i++)
            {
                int index = i;
                float left = .018f+i*.242f;
                tabButtons[i] = AddHomeControl(picker,tabs[i]+" tab",null,tabs[i],left,.79f,left+.237f,.984f,
                    HomeTone.White,() => { tab = index; Refresh(); });
            }
            for(int i=0;i<cells.Length;i++)
            {
                int index = i;
                int cols = 4;
                float x = .025f + (i % cols) * .24f;
                float y = .775f - (i / cols) * .25f;
                var cell = AddHomeControl(options,"Profile option "+i,null,"",x,y-.235f,x+.225f,y,HomeTone.White,
                    () => { choices[tab] = OptionId(index); Refresh(); });
                cells[i] = cell;
                ProfileShadow(cell.GetComponent<Image>(),3,.22f);
                models[i] = FramedAvatar(cell.transform,frames);
                checks[i] = AddImage(models[i].Rim.transform,"Selected option",Color.white,false);
                checks[i].sprite = check;
                checks[i].preserveAspect = true;
                Place(checks[i].rectTransform,.685f,-.035f,1.045f,.325f);
                swatches[i] = ProfileText(cell.transform,"Name color","",.055f,.15f,.945f,.91f,34);
            }

            void ShowPreview()
            {
                Refresh();
                OpenFeature(area);
            }
            var renamePlayer = BuildRenamePanel();
            AddIconButton(info,"Rename profile",PencilIcon(),.686f,.57f,.794f,.946f,
                () => renamePlayer(draft, text => draft = text, ShowPreview));
            AddHomeControl(panel,"Save profile",null,"Save",.275f,.051f,.725f,.151f,HomeTone.Lime,() =>
            {
                PlayerPrefs.SetString(ProfileNameKey,draft);
                PlayerPrefs.SetInt(ProfileAvatarKey,choices[0]);
                PlayerPrefs.SetInt(ProfileFrameKey,choices[1]);
                PlayerPrefs.SetInt(ProfileColorKey,choices[2]);
                PlayerPrefs.SetInt(ProfileBadgeKey,choices[3]);
                PlayerPrefs.Save();
                ShowSavedPortrait(portrait);
                homeName.text = draft;
                homeName.color = name.color;
                CloseFeatures();
            });
            var profileButton = AddPressButton(button,() =>
            {
                levelValue.text = game.LevelNumber.ToString();
                tab = 0;
                draft = ProfileName;
                choices[0] = ProfileAvatar;
                choices[1] = ProfileFrame;
                choices[2] = ProfileColor;
                choices[3] = ProfileBadge;
                ShowPreview();
            });
            homeAvatar = portrait.Slime.Root;
            ConfigureHomeIcon(profileButton);
        }

        private Text BuildLevelCalendar(RectTransform info)
        {
            var calendar = NewRect("Level calendar",info);
            Place(calendar,.79f,.12f,.978f,.91f);
            Image Part(string id,string color,float x,float y,float right,float top)
            {
                var part = AddImage(calendar,id,FromHex(color));
                part.pixelsPerUnitMultiplier = 2f;
                Place(part.rectTransform,x,y,right,top);
                return part;
            }
            ProfileShadow(Part("Calendar cover","A94122",0,0,1,.904f),4);
            Part("Page stack","E2B679",.025f,.038f,.975f,.73f);
            Part("Page edge","FFF5DA",.025f,.081f,.975f,.75f);
            Part("Top sheet","FFFFFF",.025f,.125f,.975f,.75f);
            Part("Header edge","C33224",0,.535f,1,.906f);
            Part("Calendar header","F64A32",.018f,.57f,.982f,.89f);
            foreach (float x in new[] { .215f,.785f })
            {
                Part("Binding hole","992820",x-.075f,.787f,x+.075f,.902f);
                Part("Binding","533B37",x-.06f,.804f,x+.06f,1);
                Part("Metal","FFF5DB",x-.034f,.831f,x+.034f,.98f);
            }
            ProfileText(calendar,"Level label","LEVEL",.05f,.565f,.95f,.812f,19).color = Color.white;
            var number = ProfileText(calendar,"Level number","",.065f,.125f,.935f,.543f,35);
            number.color = FromHex("243C62");
            return number;
        }

        private static Sprite PencilIcon()
        {
            const int size = 128;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,true);
            var ink = FromHex("79350D");
            var gold = FromHex("FFBF22");
            var wood = FromHex("FFEDB3");
            var eraser = FromHex("FF6475");
            var colors = new Color32[size*size];
            for (int y=0;y<size;y++)
                for (int x=0;x<size;x++)
                {
                    float u = (x+y)/(2f*size);
                    float v = Mathf.Abs(x-y)/(2f*size);
                    float half = Mathf.Min(.123f,(u-.075f)*.58f);
                    if (v > half || u > .835f) continue;
                    colors[y*size+x] = v > half-.023f || u > .811f || u < .17f ? ink :
                        u < .281f ? wood : u < .305f || (u > .64f && u < .67f) ? ink :
                        u > .72f ? eraser : u > .67f ? Color.white : x < y && v > .052f ? wood : gold;
                }
            texture.SetPixels32(colors);
            texture.Apply(true,true);
            return Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f);
        }

        private delegate void RenamePlayer(string current, Action<string> save, Action back);

        private static System.Collections.IEnumerator FocusProfileName(InputField input)
        {
            input.ActivateInputField();
            // Unity selects the entire name during LateUpdate on desktop.
            yield return null;
            if (input.isFocused)
            {
                input.MoveTextEnd(false);
                input.ForceLabelUpdate();
            }
        }

        private RenamePlayer BuildRenamePanel()
        {
            Action goBack = null;
            Action<string> commit = null;
            var rename = ProfilePanel("Enter Name",() => goBack(),out var renameArea);
            Place(renameArea,.12f,.23f,.88f,.86f);
            var prompt = ProfileText(rename,"Name prompt","",.08f,.64f,.92f,.76f,29);
            var field = AddImageBox(rename,"Profile name",.108f,.47f,.892f,.62f,Color.white);
            var value = ProfileText(field,"Display name","",.04f,0,.96f,1,32);
            value.resizeTextForBestFit = false;
            var input = field.gameObject.AddComponent<InputField>();
            input.targetGraphic = field.GetComponent<Image>();
            input.targetGraphic.raycastTarget = true;
            input.textComponent = value;
            input.customCaretColor = true;
            input.caretColor = FromHex("0058CF");
            input.caretWidth = 4;
            input.caretBlinkRate = 1.2f;
            input.selectionColor = new Color(.14f,.56f,1f,.35f);
            input.shouldHideMobileInput = true;
            // LeaderboardConfig.playerNameMaxCharacters = 12 (sharedassets1.assets pid 2695).
            input.characterLimit = 12;
            input.lineType = InputField.LineType.SingleLine;
            var length = ProfileText(rename,"Character count","",.12f,.385f,.88f,.46f,23,TextAnchor.MiddleRight);
            input.onValueChanged.AddListener(text =>
            {
                length.text = text.Length + " / " + input.characterLimit;
                prompt.text = "Enter your new name";
            });
            AddHomeControl(rename,"Save name",null,"Done",.24f,.16f,.76f,.32f,HomeTone.Lime,() =>
            {
                if (string.IsNullOrWhiteSpace(input.text))
                {
                    prompt.text = "Enter a name";
                    input.ActivateInputField();
                    return;
                }
                commit(input.text.Trim());
                goBack();
            });
            return (current,save,back) =>
            {
                commit = save;
                goBack = back;
                input.SetTextWithoutNotify(current);
                prompt.text = "Enter your new name";
                length.text = current.Length + " / " + input.characterLimit;
                OpenFeature(renameArea);
                input.StartCoroutine(FocusProfileName(input));
            };
        }
    }
}
