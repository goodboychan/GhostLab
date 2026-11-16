using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GhostLab
{
    public sealed class WorkbenchView : MonoBehaviour
    {
        public Shader surfaceShader;
        public TMP_FontAsset font;
        public Transform Table { get; private set; }
        public Transform RobotSpace { get; private set; }
        public Transform Handle { get; private set; }
        public float HandleRadius = .041f;
        public float ButtonReach = .032f;
        public readonly List<HandButton> Buttons = new List<HandButton>();
        readonly List<Material> materials = new List<Material>();
        Material teal, orange, dark, metal, ghostMaterial;
        Material bench, buttonPrimary, buttonSecondary, buttonHover, buttonPressed, buttonDisabled;
        Material buttonQuiet, buttonSaved, guideDone, guideNext;
        readonly Renderer[] guideSegments=new Renderer[4];
        bool quietControls, guideActive;
        string guideRunId, guideSavedCardId, accentedCardId;
        float savedAt=-100, guideCompleteUntil=-1;
        public int ReviewGuideStep {get;private set;}=-1;
        public bool ReviewGuideVisible {get;private set;}
        string suggestedButton;
        Shader partShader;
        readonly Dictionary<float,Mesh> plates=new Dictionary<float,Mesh>();
        MeshFilter cardIcon;
        internal ReviewNotes Notes {get; set;}
        internal SavedMoment FocusedNote {get;set;}
        internal MotionFact Focus=>FocusedNote?.fact;
        internal double? FocusMoment=>Focus?.time;
        internal enum FrontAction { PlayRange, Pause, ReplayMoment, SaveMoment }
        internal FrontAction ActionAtFront(RecordedPlayback playback)
        {
            if(playback.Playing)return FrontAction.Pause;
            if(Focus!=null && playback.Moment==RecordedPlayback.MomentPhase.Selected)return FrontAction.ReplayMoment;
            if(Focus!=null && playback.Moment==RecordedPlayback.MomentPhase.Finished)return FrontAction.SaveMoment;
            return FrontAction.PlayRange;
        }
        public bool ShelfVisible => recordedMode && shelf && !adjusting;
        ArmView arm, ghost;
        Transform payload, obstacle, issueMarker, rail;
        Transform tableSurface, frontEdge, statusStrip, reviewHeader, backdrop;
        LineRenderer pathLine;
        TextMeshPro title, status, hint, saveText, heightText, scope, trailLegend;
        Renderer handleRenderer;
        bool adjusting, reviewTools, jointDetails, shelf, extras;
        // The bundled recording: rollout_main012_1008_004335, a successful learned ACT policy run
        // that picks up a cola can and places it upright on a coaster (source episode.json).
        const string ExampleTitle = "Policy run · Can to coaster";
        string pressed;
        readonly string[] pointerTargets=new string[2];
        readonly bool[] pointerClosed=new bool[2];
        readonly string[] pokeTargets=new string[2];
        readonly bool[] pokePoses=new bool[2],pokeHeld=new bool[2];
        int pointerOwner=-1,guideHand;
        public bool UsesPokePointer(int hand)=>pokePoses[hand] && pointerOwner<0 && !pointerClosed[hand];
        string PointerTarget(int hand)=>UsesPokePointer(hand)?pokeTargets[hand]:pointerTargets[hand];
        public string HoverTarget=>PointerTarget(guideHand);
        public bool PointerHeld(int hand)=>(UsesPokePointer(hand) && pokeHeld[hand]) || (pressed!=null && pointerOwner==hand);
        public bool PointerReady(int hand)=>PointerTarget(hand)!=null && (pointerOwner<0 || pointerOwner==hand);
        PinchGuide pinchGuide;
        AudioSource audioFeedback;
        AudioClip pressTone, releaseTone, savedTone;
        bool recordedMode;
        bool liveMode;
        public bool RecordedAvailable { get; set; }
        public bool LiveAvailable { get; set; }
        public bool HasLocalClip { get; set; }
        public Transform SeekHandle { get; private set; }
        Transform seekLine, rangeBand;
        const float SeekStartX = -.235f, SeekEndX = .235f;
        const float SeekY=.096f, SeekZ=-.265f;
        static readonly Vector3 MainRecenterPosition = new Vector3(-.215f,.255f,-.205f);
        HandButton recenterButton;
        Vector3 adjustRecenterPosition;
        float centeredUntil = -1;
        public Transform FindTableControl { get; private set; }
        float outsideSince = -1;
        readonly Color Teal = new Color(.15f, .95f, .83f);

        public void Construct()
        {
            teal = MakeMaterial(Teal);
            orange = MakeMaterial(new Color(1, .48f, .23f));
            dark = MakeMaterial(new Color(.065f, .105f, .13f));
            metal = MakeMaterial(new Color(.33f, .43f, .49f));
            ghostMaterial = MakeMaterial(new Color(.12f, .53f, .50f, .24f), true);
            Table = new GameObject("Workbench placement").transform; Table.SetParent(transform, false);
            var key=new GameObject("Bench key").AddComponent<Light>();
            key.transform.SetParent(Table,false);
            key.transform.localRotation=Quaternion.LookRotation(new Vector3(.50f,-.80f,.39f),Vector3.up);
            key.type=LightType.Directional; key.color=new Color(1,.95f,.87f); key.intensity=1.12f;
            key.shadows=LightShadows.None; key.renderMode=LightRenderMode.ForcePixel;
            // A 12 m gradient shell behind the bench; the camera's solid colour stays the fallback.
            var backdropShader=Resources.Load<Shader>("SO101/Backdrop");
            if (backdropShader && backdropShader.isSupported)
            {
                var backdropMaterial=new Material(backdropShader){enableInstancing=true}; materials.Add(backdropMaterial);
                float scale=transform.lossyScale.x>1e-4f?24f/transform.lossyScale.x:24f;
                backdrop=Solid("Backdrop",PrimitiveType.Sphere,transform,Vector3.zero,Vector3.one*scale,backdropMaterial);
            }
            partShader=Resources.Load<Shader>("SO101/RecordedSurface");
            var plateShader=Resources.Load<Shader>("SO101/ButtonSurface");
            buttonPrimary=MakeMaterial(new Color(.16f,.43f,.37f),shader:plateShader);
            buttonSecondary=MakeMaterial(new Color(.16f,.21f,.20f),shader:plateShader);
            buttonHover=MakeMaterial(new Color(.20f,.56f,.48f),shader:plateShader);
            buttonPressed=MakeMaterial(new Color(.56f,.81f,.70f),shader:plateShader);
            buttonDisabled=MakeMaterial(new Color(.13f,.16f,.15f),shader:plateShader);
            buttonQuiet=MakeMaterial(new Color(.095f,.14f,.14f),shader:plateShader);
            buttonSaved=MakeMaterial(new Color(.19f,.46f,.39f),shader:plateShader);
            guideDone=MakeMaterial(new Color(.18f,.45f,.40f));
            guideNext=MakeMaterial(new Color(.20f,.27f,.28f));
            bench=MakeMaterial(new Color(.32f,.37f,.33f),shader:Resources.Load<Shader>("SO101/BenchSurface"));
            tableSurface = Solid("Table", PrimitiveType.Cube, Table, new Vector3(0,-.0175f,0), new Vector3(.82f,.026f,.54f), bench);
            frontEdge = Solid("Front edge", PrimitiveType.Cube, Table, new Vector3(0,-.017f,-.271f), new Vector3(.812f,.004f,.003f), PartMaterial(new Color(.21f,.36f,.30f),.30f));
            RobotSpace = new GameObject("Robot local meters").transform;
            RobotSpace.SetParent(Table, false); RobotSpace.localPosition = new Vector3(-.28f,0,.075f);
            arm = new ArmView(this, RobotSpace, PartMaterial(new Color(.43f,.52f,.50f),.32f),
                PartMaterial(new Color(.85f,.84f,.76f),.34f),PartMaterial(new Color(.30f,.60f,.51f),.42f), "DemoArm");
            ghost = new ArmView(this, RobotSpace, ghostMaterial, ghostMaterial, ghostMaterial, "Evaluated ghost");
            payload = Solid("Payload", PrimitiveType.Cube, RobotSpace, default, Vector3.one*.03f, orange);
            obstacle = Solid("Obstacle", PrimitiveType.Cube, RobotSpace, default, Vector3.one, dark);
            foreach (double x in new[] { .22, .48 })
                Solid("Support pad", PrimitiveType.Cube, RobotSpace, new Vector3((float)x,.012f,0),
                    new Vector3(.07f,.024f,.09f), metal);
            Handle = Solid("Clearance handle", PrimitiveType.Sphere, RobotSpace, default, Vector3.one*.07f, teal);
            handleRenderer = Handle.GetComponent<Renderer>();
            rail = Solid("Vertical editing axis", PrimitiveType.Cylinder, RobotSpace, new Vector3(.35f,.33f,0),
                new Vector3(.003f,.25f,.003f), metal);
            issueMarker = Solid("First detected issue", PrimitiveType.Sphere, RobotSpace, default, Vector3.one*.025f, orange);
            pathLine = Line("Evaluated FK path", RobotSpace, teal, .004f);
            title = Text("Task title", Table, new Vector3(0,.49f,.10f), .72f,.065f, 36, TextAlignmentOptions.Center);
            status = Text("Validation", Table, new Vector3(0,.44f,.10f), .70f,.06f, 29, TextAlignmentOptions.Center);
            hint = Text("Instruction", Table, new Vector3(0,.39f,.10f), .74f,.055f, 19, TextAlignmentOptions.Center);
            heightText = Text("Height", Handle, new Vector3(0,.75f,0), 1.8f,.5f, 19, TextAlignmentOptions.Center);
            // Child of a scaled primitive: use world-equivalent scale and position below.
            heightText.transform.SetParent(RobotSpace, false);
            statusStrip=Solid("Status strip",PrimitiveType.Cube,Table,new Vector3(0,.18f,-.205f),new Vector3(.65f,.027f,.018f),dark);
            reviewHeader=Solid("Clip information panel",PrimitiveType.Cube,Table,new Vector3(-.188f,.432f,.177f),
                new Vector3(.332f,.115f,.012f),dark);
            reviewHeader.gameObject.SetActive(false);
            trailLegend=Text("Review path legend",Table,new Vector3(-.188f,.349f,.156f),.313f,.045f,13,TextAlignmentOptions.Center);
            trailLegend.gameObject.SetActive(false);
            for(int i=0;i<guideSegments.Length;i++)
            {
                var segment=Solid("Review progress "+(i+1),PrimitiveType.Cube,Table,
                    new Vector3(-.308f+i*.08f,.334f,.162f),new Vector3(.072f,.003f,.003f),guideNext);
                guideSegments[i]=segment.GetComponent<Renderer>();segment.gameObject.SetActive(false);
            }
            pinchGuide=new PinchGuide(this,dark);
            saveText = Text("Save status", Table, new Vector3(.24f,.18f,-.218f), .16f,.027f, 14, TextAlignmentOptions.Center);
            scope = Text("Scope", Table, new Vector3(-.09f,.18f,-.218f), .46f,.027f, 13, TextAlignmentOptions.Center);
            scope.text = "DemoArm  /  Virtual model  /  Local drafts";
            CreateButtons();
            AddButton("Recorded run", "Recorded run", new Vector3(0,.255f,-.205f), false, false);
            AddButton("Live monitor", "Live monitor", new Vector3(.215f,.255f,-.205f), false, false);
            AddButton("Meta loop","Meta loop",new Vector3(.215f,.323f,-.205f),false,false,width:.175f);
            AddButton("Try motion notes","Try motion notes",new Vector3(0,.323f,-.205f),false,false,width:.198f);
            string[] replay = { "Record play", "Record back", "Record forward", "Record restart", "Record more", "Record tools" };
            string[] labels = { "Play", "Back 5s", "Forward 5s", "Restart", "More", "Review tools" };
            for (int i = 0; i < replay.Length; i++)
            {
                var button=AddButton(replay[i], labels[i], new Vector3((i%3-1)*.18f,.106f-(i/3)*.061f,-.13f), false, true,width:.165f);
                if(i==0){button.Label.enableAutoSizing=true;button.Label.fontSizeMin=12;button.Label.fontSizeMax=22;button.Label.textWrappingMode=TextWrappingModes.NoWrap;}
            }
            AddButton("Record live","Back to live",new Vector3(0,.045f,-.13f),false,true,width:.165f);
            string[] tools={"Record in","Record out","Record full","Record speed","Record source"};
            string[] toolLabels={"Set start","Set end","Full clip","Speed 1x","My clip"};
            for(int i=0;i<tools.Length;i++)
                AddButton(tools[i],toolLabels[i],new Vector3((i%3-1)*.18f,.106f-(i/3)*.061f,-.13f),false,true,tools:true,width:.165f);
            AddButton("Record adjust","Adjust table",new Vector3(.268f,.394f,.170f),false,true,width:.159f);
            // Secondary modes sit one step away, behind More on the front row.
            AddButton("Simulation","Simulation",new Vector3(-.18f,.106f,-.13f),false,true,width:.165f);
            AddButton("Record loop","Meta loop",new Vector3(0,.106f,-.13f),false,true,width:.165f);
            AddButton("Record notes demo","Try motion notes",new Vector3(.078f,.326f,.170f),false,true,width:.18f);
            AddButton("Record range play","Play range",new Vector3(.078f,.326f,.170f),false,true,width:.18f);
            AddButton("Record details","Details",new Vector3(.268f,.462f,.170f),false,true,width:.159f);
            AddButton("Review library","Saved reviews",new Vector3(.078f,.394f,.170f),false,true,width:.174f);
            AddButton("Review tag","Tag",new Vector3(-.18f,.106f,-.13f),false,true,width:.165f);
            AddButton("Review save","Save range",new Vector3(0,.106f,-.13f),false,true,width:.165f);
            AddButton("Review next","Next card",new Vector3(.18f,.106f,-.13f),false,true,width:.165f);
            for(int i=0;i<2;i++)
            {
                // Shifted right of the recorded gripper's working area so choosing a note never hides it.
                var note=AddButton("Review moment "+i,"",new Vector3(.239f,.255f-i*.073f,-.085f),false,true,width:.302f);
                note.Label.alignment=TextAlignmentOptions.Left;note.Label.enableAutoSizing=true;
                note.Label.fontSizeMin=12;note.Label.fontSizeMax=17;note.Label.margin=new Vector4(.45f,0,.35f,0);
            }
            AddButton("Review retry","Retry Meta",new Vector3(.268f,.326f,.170f),false,true,width:.159f);
            var card=AddButton("Review card","No saved review",new Vector3(-.09f,.045f,-.13f),false,true,width:.345f);
            card.Label.enableAutoSizing=true;card.Label.fontSizeMin=12;card.Label.fontSizeMax=17;
            var icon=new GameObject("Saved pose preview");icon.transform.SetParent(card.Surface,false);
            icon.transform.localPosition=new Vector3(-.365f,0,-.65f);
            icon.transform.localScale=new Vector3(1/.345f,1/.054f,1/.024f);
            cardIcon=icon.AddComponent<MeshFilter>();
            var iconRenderer=icon.AddComponent<MeshRenderer>();
            iconRenderer.sharedMaterial=MakeMaterial(Color.white,shader:plateShader);
            iconRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            icon.SetActive(false);
            string[] monitor = { "Live simulation", "Live recorded", "Live reconnect", "Live disconnect", "Live adjust", "Live side" };
            string[] monitorLabels = { "Simulation", "Recorded run", "Reconnect", "Disconnect", "Adjust table", "Switch side" };
            for (int i = 0; i < monitor.Length; i++)
                AddButton(monitor[i], monitorLabels[i], new Vector3((i%3-1)*.215f,.13f-(i/3)*.067f,-.205f), false, false, true);
            AddButton("Live wrist", "Wrist camera", new Vector3(.215f,.255f,-.205f), false, false, true);
            AddButton("Live capture","Record 20s",new Vector3(0,.255f,-.205f),false,false,true);
            AddButton("Live stop","Stop & save",new Vector3(0,.193f,-.205f),false,false,true);
            AddButton("Live details","Joints",new Vector3(.32f,.326f,-.04f),false,false,true,width:.143f);
            seekLine = Solid("Recording timeline",PrimitiveType.Cube,Table,new Vector3((SeekStartX+SeekEndX)/2,SeekY,SeekZ),new Vector3(SeekEndX-SeekStartX,.005f,.005f),metal);
            rangeBand=Solid("Replay interval",PrimitiveType.Cube,Table,new Vector3(0,SeekY,SeekZ-.004f),Vector3.one*.01f,teal);
            rangeBand.gameObject.SetActive(false);
            SeekHandle = Solid("Recording seek",PrimitiveType.Cube,Table,new Vector3(SeekStartX,SeekY,SeekZ-.007f),
                new Vector3(.012f,.035f,.011f),MakeMaterial(new Color(.98f,.98f,.91f)));
            seekLine.gameObject.SetActive(false); SeekHandle.gameObject.SetActive(false);
            FindTableControl = new GameObject("Find table control").transform;
            FindTableControl.SetParent(transform,false);
            Solid("Find table button",PrimitiveType.Cube,FindTableControl,Vector3.zero,new Vector3(.20f,.055f,.018f),dark);
            Text("Find table label",FindTableControl,new Vector3(0,0,-.012f),.19f,.05f,23,TextAlignmentOptions.Center).text = "Find table";
            FindTableControl.gameObject.SetActive(false);
            audioFeedback=gameObject.AddComponent<AudioSource>(); audioFeedback.playOnAwake=false; audioFeedback.spatialBlend=0;
            pressTone=Tone("Pinch",530,.025f); releaseTone=Tone("Release",780,.043f); savedTone=Tone("Review saved",980,.12f);
        }
        static AudioClip Tone(string name,float hz,float seconds)
        {
            const int rate=22050; var pcm=new float[(int)(rate*seconds)];
            for(int i=0;i<pcm.Length;i++)
            {
                float n=(float)i/pcm.Length;
                pcm[i]=Mathf.Sin(2*Mathf.PI*hz*i/rate)*Mathf.Min(1,n*12)*(1-n)*(1-n)*.11f;
            }
            var clip=AudioClip.Create(name,pcm.Length,1,rate,false); clip.SetData(pcm,0); return clip;
        }
        HandButton AddButton(string id, string label, Vector3 position, bool placement, bool recorded, bool live=false, bool tools=false,float width=.198f)
        {
            var surface = Solid(id,PrimitiveType.Cube,Table,position,new Vector3(width,.054f,.024f),buttonSecondary);
            if (!plates.TryGetValue(width,out var plate)) plates.Add(width,plate=ButtonPlate.Create(width));
            surface.GetComponent<MeshFilter>().sharedMesh=plate;
            var text = Text(id+" label",Table,position+new Vector3(0,0,-.014f),width-.008f,.05f,width<.15f?17:22,TextAlignmentOptions.Center);
            text.text=label;
            var button=new HandButton(id,surface,text,placement,recorded,live,tools); Buttons.Add(button);
            return button;
        }
        public Material PartMaterial(Color tint,float smoothness)
        {
            var material=MakeMaterial(tint,shader:partShader);
            material.SetFloat("_Smoothness",smoothness);
            return material;
        }
        public Material MakeMaterial(Color color, bool transparent = false, Shader shader = null)
        {
            var material = new Material(shader ? shader : surfaceShader) { color = color, enableInstancing = true };
            if (transparent)
            {
                material.SetFloat("_Surface", 1);
                material.SetFloat("_Blend", 0);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = 3000;
            }
            materials.Add(material); return material;
        }
        public Transform Solid(string name, PrimitiveType primitive, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(primitive); go.name = name;
            go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = scale;
            Destroy(go.GetComponent<Collider>());
            var renderer = go.GetComponent<Renderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }
        public LineRenderer Line(string name, Transform parent, Material material, float width)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>(); line.useWorldSpace = false;
            line.sharedMaterial = material; line.widthMultiplier = width;
            line.numCornerVertices = 2; line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }
        internal TextMeshPro Text(string name, Transform parent, Vector3 position, float width, float height,
            float size, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.transform.localPosition = position; go.transform.localScale = Vector3.one*.01f;
            var text = go.AddComponent<TextMeshPro>(); text.font = font;
            text.fontSize = size; text.alignment = alignment; text.color = new Color(.83f,.91f,.93f);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.rectTransform.sizeDelta = new Vector2(width/.01f, height/.01f);
            return text;
        }
        void CreateButtons()
        {
            string[] main = { "Preview", "Edit path", "Undo", "Reset path", "Try another", "Adjust table" };
            string[] placement = { "Table up", "Table down", "Recenter", "Closer", "Farther", "Done" };
            for (int mode = 0; mode < 2; mode++)
                for (int i = 0; i < 6; i++)
                {
                    string id = mode == 0 ? main[i] : placement[i];
                    Vector3 position = new Vector3((i%3-1)*.215f, .13f-(i/3)*.067f, -.205f);
                    var button=AddButton(id,id,position,mode==1,false);
                    if (id == "Recenter")
                    {
                        recenterButton = button;
                        adjustRecenterPosition = position;
                    }
                }
            ToggleAdjust(false);
        }
        public void ToggleAdjust(bool value)
        {
            adjusting = value;
            Vector3 position = adjusting ? adjustRecenterPosition : recordedMode ? new Vector3(.078f,.462f,.170f) : MainRecenterPosition;
            recenterButton.Surface.localPosition = position;
            recenterButton.Surface.localScale = new Vector3(recordedMode&&!adjusting?.178f:.198f,.054f,.024f);
            recenterButton.Label.transform.localPosition = position + new Vector3(0,0,-.014f);
        }
        bool ShowButton(HandButton button)
        {
            if (button == recenterButton) return true;
            if (adjusting) return button.Placement;
            if (liveMode) return button.Live;
            if (recordedMode)
            {
                if (!button.Recorded) return false;
                if (button.Id=="Record tools" || button.Id=="Record details" || button.Id=="Record adjust" || button.Id=="Review library") return true;
                if (button.Id=="Record more") return !shelf && !reviewTools;
                if (button.Id=="Simulation" || button.Id=="Record loop") return !shelf && !reviewTools && extras;
                if (button.Id=="Record notes demo") return !shelf && !FocusMoment.HasValue;
                if (button.Id=="Record range play") return !shelf && FocusMoment.HasValue;
                if (button.Id.StartsWith("Review ",StringComparison.Ordinal)) return shelf;
                return !shelf && button.Tools==reviewTools && !extras;
            }
            return !button.Placement && !button.Live && !button.Recorded;
        }
        void PaintButton(HandButton button)
        {
            if (button == recenterButton) button.Label.text = Time.unscaledTime < centeredUntil ? "Centered" : "Recenter";
            bool down=button.Enabled && button.Id==pressed;
            bool primary=adjusting ? button.Id=="Done" : recordedMode ? button.Id==(shelf?"Review save":"Record play") :
                liveMode ? button.Id=="Live stop" || (button.Id=="Live capture" && button.Enabled) :
                button.Id==(HasLocalClip?"Preview":Notes?.Bundle!=null?"Try motion notes":"Recorded run");
            if(recordedMode && suggestedButton!=null)primary=button.Id==suggestedButton;
            bool quiet=recordedMode && quietControls && !primary && !button.Hovered;
            bool saved=recordedMode && shelf && button.Id=="Review card" && accentedCardId!=null && Time.unscaledTime-savedAt<4;
            button.Label.color=down?new Color(.05f,.14f,.12f):!button.Enabled?new Color(.54f,.59f,.55f):
                quiet?new Color(.68f,.75f,.72f):new Color(.94f,.95f,.87f);
            button.Face.sharedMaterial=!button.Enabled?buttonDisabled:down?buttonPressed:
                button.Hovered?buttonHover:saved?buttonSaved:primary?buttonPrimary:quiet?buttonQuiet:buttonSecondary;
        }
        public void BeginSelection(string id)
        { pressed=id; audioFeedback.PlayOneShot(pressTone); }
        public void EndSelection(bool completed)
        { if(pressed!=null && completed) audioFeedback.PlayOneShot(releaseTone); pressed=null; }
        public void ToggleReviewTools() {extras=false;if(shelf){shelf=false;reviewTools=false;} else reviewTools=!reviewTools;}
        public void ToggleShelf() {shelf=!shelf;reviewTools=false;extras=false;}
        public void ToggleExtras() {extras=!extras;reviewTools=false;}
        public void SavedSound() {audioFeedback.PlayOneShot(savedTone);}
        internal void BeginReviewGuide(string runId)
        {
            guideActive=true;guideRunId=runId;guideSavedCardId=null;guideCompleteUntil=-1;
        }
        internal void ReviewSaved(string cardId,bool moment)
        {
            accentedCardId=cardId;savedAt=Time.unscaledTime;
            if(guideActive && moment)guideSavedCardId=cardId;
        }
        internal bool ReviewOpened(string cardId)
        {
            if(!guideActive || cardId!=guideSavedCardId)return false;
            guideActive=false;guideSavedCardId=null;guideCompleteUntil=Time.unscaledTime+3;
            return true;
        }
        void UpdateReviewGuide(RecordedPlayback playback,SavedReview card,string notice)
        {
            bool complete=Time.unscaledTime<guideCompleteUntil;
            ReviewGuideVisible=(guideActive||complete) && playback.RunId==guideRunId &&
                !adjusting && !jointDetails && !reviewTools && !extras && (shelf||Focus!=null||complete);
            ReviewGuideStep=!ReviewGuideVisible?-1:complete?4:guideSavedCardId!=null?3:
                Focus==null?0:playback.Moment==RecordedPlayback.MomentPhase.Finished?2:1;
            suggestedButton=null;
            for(int i=0;i<guideSegments.Length;i++)
            {
                guideSegments[i].gameObject.SetActive(ReviewGuideVisible);
                guideSegments[i].sharedMaterial=i<ReviewGuideStep?guideDone:i==ReviewGuideStep?teal:guideNext;
            }
            bool saved=card?.id==accentedCardId && Time.unscaledTime-savedAt<4;
            if(card?.id!=accentedCardId)accentedCardId=null;
            if(saved)
            {
                float blend=.5f+.5f*Mathf.Sin((Time.unscaledTime-savedAt)*Mathf.PI*2);
                buttonSaved.color=Color.Lerp(new Color(.16f,.38f,.33f),new Color(.25f,.54f,.45f),blend);
            }
            if(!string.IsNullOrEmpty(notice) && notice.StartsWith("Could not",StringComparison.Ordinal))return;
            if(ReviewGuideVisible)
            {
                switch(ReviewGuideStep)
                {
                    case 0:
                        status.text="1 / 4 · Select a note";
                        hint.text=(Notes?.Status??"")+"\nPress a time card on the right.";
                        suggestedButton=shelf?"Review moment 0":"Record notes demo";break;
                    case 1:
                        hint.text=playback.Playing?$"2 / 4 · Slow replay · {playback.Elapsed:0.00}s\nWatch the highlighted joint.":
                            "2 / 4 · Press Replay moment below.";
                        suggestedButton="Record play";break;
                    case 2:
                        hint.text=$"3 / 4 · Stopped at {playback.Elapsed:0.00}s\nPress Save this moment below.";
                        suggestedButton="Record play";break;
                    case 3:
                        status.text="Saved on this headset";
                        hint.text=(card?.id==guideSavedCardId?"4 / 4 · Open the highlighted card.":
                            "4 / 4 · Next card: find your moment.")+"\n"+(Notes?.Status??"");
                        suggestedButton=card?.id==guideSavedCardId?"Review card":"Review next";break;
                    case 4:
                        hint.text="Review complete · Ready to revisit.";break;
                }
            }
            else if(saved && shelf && !jointDetails && !adjusting)
            {
                status.text="Saved on this headset";
                hint.text="Open the highlighted card below.\n"+(Notes?.Status??"");
                suggestedButton="Review card";
            }
        }
        public void ToggleJointDetails() { jointDetails=!jointDetails; if(recordedMode) PlaceReviewPanel(); }
        void PlaceReviewPanel()
        {
            float height=jointDetails?.263f:.161f;
            trailLegend.transform.localPosition=new Vector3(-.188f,jointDetails?.252f:.351f,.156f);
            reviewHeader.localScale=new Vector3(.332f,height,.012f);
            reviewHeader.localPosition=new Vector3(-.188f,.492f-height*.5f,.177f);
        }
        public void SetRecordedMode(bool value)
        {
            quietControls=false;suggestedButton=null;ReviewGuideVisible=false;
            foreach(var segment in guideSegments)segment.gameObject.SetActive(false);
            recordedMode = value; liveMode = false; reviewTools=false; jointDetails=false; shelf=false; extras=false; ToggleAdjust(false);
            reviewHeader.gameObject.SetActive(value);
            trailLegend.gameObject.SetActive(value);
            pinchGuide.Hide();
            if(value) PlaceReviewPanel();
            PlaceHeader(title,value,.49f,.467f,.72f,.065f,36,21);
            PlaceHeader(status,value,.44f,.434f,.70f,.06f,29,18);
            status.enableAutoSizing=value;status.fontSizeMin=13;status.fontSizeMax=18;
            status.textWrappingMode=value?TextWrappingModes.NoWrap:TextWrappingModes.Normal;
            PlaceHeader(hint,value,.39f,.396f,.74f,.055f,19,15);
            statusStrip.gameObject.SetActive(!value); scope.gameObject.SetActive(!value);saveText.gameObject.SetActive(!value);
            statusStrip.localPosition=new Vector3(0,value?.162f:.18f,value?-.13f:-.205f);
            statusStrip.localScale=new Vector3(value?.56f:.65f,.027f,.018f);
            scope.transform.localPosition=statusStrip.localPosition+new Vector3(value?-.06f:-.09f,0,-.013f);
            saveText.transform.localPosition=statusStrip.localPosition+new Vector3(value?.214f:.24f,0,-.013f);
            rangeBand.gameObject.SetActive(false);
            bench.SetVector("_Feet",new Vector4(-.28f,.075f,2,2));
            bench.SetVector("_Foot",new Vector4(.025f,.024f,0,0));
            tableSurface.gameObject.SetActive(true); frontEdge.gameObject.SetActive(true);
            if (backdrop) backdrop.gameObject.SetActive(true);
            RobotSpace.gameObject.SetActive(!value);
            seekLine.gameObject.SetActive(value); SeekHandle.gameObject.SetActive(value);
        }
        static void PlaceHeader(TextMeshPro text,bool review,float normalY,float reviewY,float width,float height,int normalSize,int reviewSize)
        {
            text.transform.localPosition=review?new Vector3(-.188f,reviewY,.156f):new Vector3(0,normalY,.10f);
            text.rectTransform.sizeDelta=new Vector2((review?.309f:width)/.01f,height/.01f);
            text.alignment=review?TextAlignmentOptions.Left:TextAlignmentOptions.Center;
            text.fontSize=review?reviewSize:normalSize;
        }
        public void SetLiveMode()
        {
            SetRecordedMode(false);
            liveMode = true;
            tableSurface.gameObject.SetActive(false); frontEdge.gameObject.SetActive(false);
            // Live mode may show passthrough, which needs the camera's clear colour.
            if (backdrop) backdrop.gameObject.SetActive(false);
            RobotSpace.gameObject.SetActive(false);
        }
        public void UpdateLivePresentation(Session session, LiveMonitor monitor, LiveStatus state, string save, string roomStatus,
            bool cameraAvailable, bool cameraOpen,LiveCapture capture,string clipNotice,bool hasClip,bool retry)
        {
            title.text = "GHOSTLAB  /  SO-101 Follower";
            string label = state switch {
                LiveStatus.Live => "Live joints", LiveStatus.Stale => "State stale",
                LiveStatus.OutsideRange => "Outside range: " + monitor.RangeLabel,
                LiveStatus.Unavailable => "Follower unavailable", LiveStatus.ProfileMismatch => "Profile mismatch",
                LiveStatus.Disconnected => "Disconnected", _ => "Waiting for GX10"
            };
            status.text = capture==null ? label : $"Recording  {capture.TimeUsed(LiveObserverClient.Now):0.0} / 20s  ·  {label}";
            status.color = capture!=null ? new Color(1,.65f,.37f) : state == LiveStatus.Live ? Teal : new Color(1,.65f,.32f);
            double[] q = monitor.Measured;
            const double degrees = 180 / Math.PI;
            string grip = monitor.GripperTicks.HasValue ? monitor.GripperTicks.Value + " ticks" : $"{monitor.GripperPercent:0.0}%";
            bool reconnectForCapture=state==LiveStatus.Disconnected || state==LiveStatus.Stale || state==LiveStatus.Unavailable;
            hint.text = adjusting ? "Pinch a button to adjust your workbench" :
                !jointDetails ? (!string.IsNullOrEmpty(clipNotice)?clipNotice:capture!=null?"Move the physical arm":
                    reconnectForCapture?"Connect to record, then pinch Record 20s":state==LiveStatus.Waiting?
                    "Waiting for a measured pose":"Record the physical arm for 20 seconds") :
                q == null ? "Waiting for measured joints" :
                $"{monitor.ChannelLabel(0)} {q[0]*degrees:0.0}°   {monitor.ChannelLabel(1)} {q[1]*degrees:0.0}°   {monitor.ChannelLabel(2)} {q[2]*degrees:0.0}°\n" +
                $"{monitor.ChannelLabel(3)} {q[3]*degrees:0.0}°   {monitor.ChannelLabel(4)} {q[4]*degrees:0.0}°   {monitor.ChannelLabel(5)} {grip}";
            scope.text = roomStatus + "  /  Model unaligned";
            if(!jointDetails && capture==null && !retry && (HoverTarget!=null || pressed!=null))hint.text=GestureInstruction(false);
            saveText.text = retry?"Clip not saved":capture!=null?"Recording":hasClip?"Clip saved":save;
            foreach (HandButton button in Buttons)
            {
                bool visible = ShowButton(button) && (button.Id!="Live stop" || capture!=null);
                button.Surface.gameObject.SetActive(visible); button.Label.gameObject.SetActive(visible);
                button.Enabled = visible && !session.Suspended;
                if (button.Id == "Live disconnect") button.Enabled &= state != LiveStatus.Disconnected;
                if (button.Id=="Live capture")
                {
                    button.Label.text=capture!=null?"Recording":retry?"Retry save":reconnectForCapture?"Connect to record":
                        state==LiveStatus.Waiting?"Connecting":"Record 20s";
                    button.Enabled &= capture==null && (retry || reconnectForCapture || state==LiveStatus.Live || state==LiveStatus.OutsideRange);
                }
                if (button.Id=="Live recorded") button.Label.text=hasClip?"Review clip":"Example";
                if (button.Id=="Live details") button.Label.text=jointDetails?"Hide joints":"Joints";
                if (button.Id == "Live wrist")
                {
                    button.Enabled &= cameraAvailable;
                    button.Label.text = cameraOpen ? "Hide camera" : "Wrist camera";
                }
                if (visible) PaintButton(button);
            }
        }
        public double SeekFraction(Vector3 world) =>
            Mathf.InverseLerp(SeekStartX,SeekEndX,Table.InverseTransformPoint(world).x);
        public void SetRecordedFootprints(bool paired,bool demo=false,bool hideTarget=false)
        {
            var basePosition=RecordedRobotView.DemoBase;
            bench.SetVector("_Feet",demo?new Vector4(basePosition.x,basePosition.z,2,2):
                paired?new Vector4(-.22f,.12f,hideTarget?2:.07f,hideTarget?2:.12f):new Vector4(-.08f,.09f,2,2));
            bench.SetVector("_Foot",new Vector4(.07f,.004f,0,0));
        }
        public void ShowCardPose(Vector3[] points)
        {
            if(cardIcon.sharedMesh) Destroy(cardIcon.sharedMesh);
            cardIcon.sharedMesh=points==null?null:ReviewPoseIcon.Create(points);
            cardIcon.gameObject.SetActive(points!=null);
        }
        public void UpdateRecordedPresentation(Session session, RecordedPlayback playback, RecordedPose pose,bool hasClip,bool isClip,bool returnToLive,
            SavedReview card=null,int cardCount=0,string tag="Interest",string guide="")
        {
            bool demo=playback.SourceType=="Synthetic";
            title.text = demo ? "Meta loop  /  Simulation" : isClip ? playback.Title : ExampleTitle;
            status.text = (pose.IsGap ? "Gap" : playback.Playing ? "Playing" : "Paused") +
                $"  {playback.Elapsed:0.0}/{playback.Duration:0.0}s  ·  {playback.DisplaySpeed:0.##}x";
            status.color = pose.IsGap ? new Color(1,.65f,.32f) : Teal;
            string instruction=playback.HasRange?$"Selected   {playback.RangeStart:0.0}–{playback.RangeEnd:0.0}s":
                demo?"Simulated joint motion":playback.HasTargetChannel?"Solid measured arm   ·   Amber logged target (unverified)":"Measured joints   ·   No target recorded";
            if (reviewTools && !playback.HasRange) instruction="Scrub to a time, then set the start or end";
            if (jointDetails && pose.MeasuredValid)
            {
                var q=pose.MeasuredRadians; const double deg=180/Math.PI;
                string grip=pose.GripperTicks.HasValue?pose.GripperTicks+" ticks":pose.MeasuredGripperPercent.HasValue?$"{pose.MeasuredGripperPercent:0}%":"—";
                instruction=$"Pan {q[0]*deg:0}°   Lift {q[1]*deg:0}°   Elbow {q[2]*deg:0}°\nWrist {q[3]*deg:0}°   Roll {q[4]*deg:0}°   Grip {grip}";
                if (pose.OutsideRangeJoints?.Length>0) instruction+="  *Range";
            }
            if (jointDetails) instruction+=demo?"\nSimulated joints  ·  Model tip\nVirtual drawing":
                "\nMeasured joints  ·  FK tip estimate\n"+(playback.HasTargetChannel?"Logged target (unverified)":"No target recorded");
            else if(shelf) instruction=!string.IsNullOrEmpty(guide)&&(guide.StartsWith("Review saved")||guide.StartsWith("Could not"))?guide:
                playback.HasRange?$"Tag a review  ·  {playback.RangeStart:0.0}-{playback.RangeEnd:0.0}s":"Set a range in Review tools";
            else if(!string.IsNullOrEmpty(guide)) instruction=guide;
            else if(!playback.HasRange) instruction="Pinch the timeline to scrub";
            if(shelf && card!=null && Notes?.CardId==card.id)
                instruction=(guide=="Moment saved"?"Moment saved   ·   ":guide?.StartsWith("Review saved",StringComparison.Ordinal)==true?"Review saved   ·   ":"")+Notes.Status;
            if(ShelfVisible && Notes?.Count>0)pinchGuide.Show(GestureInstruction(true),pressed!=null,UsesPokePointer(guideHand));
            else pinchGuide.Hide();
            bool focused=Focus!=null && playback.Moment!=RecordedPlayback.MomentPhase.None;
            quietControls=focused && !jointDetails && !adjusting;
            trailLegend.text=demo?"Blue stroke · Simulated model tip":focused?
                "<color=#91D8C6>Teal · Model tip near event</color>":
                "<color=#91D8C6>Tip path · Model estimate</color>"+(playback.HasTargetChannel?"\n<color=#DBB891>Amber arm · Logged target (unverified)</color>":"");
            if(focused)
            {
                string name=MotionEvidence.EventLabel(Focus);
                bool ended=playback.Moment==RecordedPlayback.MomentPhase.Finished;
                status.text=ended?"Replay finished · "+name:$"{name} · {Focus.time:0.00}s";
                if(!jointDetails)instruction=ended?$"Event {Focus.time:0.00}s · Stopped at {playback.Elapsed:0.00}s":
                    playback.Playing?$"Slow replay · {playback.Elapsed:0.00}s · 0.25x":
                    HoverTarget=="Record play" || pressed=="Record play"?GestureInstruction(false):"Use Replay moment on the front row";
                if(guide=="Could not save moment")instruction=guide+". Try again.";
                else if(!jointDetails && UsesPokePointer(guideHand))instruction=GestureInstruction(false);
            }
            if (jointDetails && !string.IsNullOrEmpty(playback.PartialReason)) instruction+="  ·  "+playback.PartialReason;
            if(!focused && !shelf && !jointDetails && (HoverTarget!=null || pressed!=null))instruction=GestureInstruction(false);
            hint.text=adjusting?"Reach to a button, pinch, then open":pose.IsGap&&!shelf?
                (pose.MeasuredValid?"Logged target missing":"Missing measured pose"):instruction;
            // Expand the side note only when details are requested; keep text above the arm.
            hint.transform.localPosition=new Vector3(-.188f,jointDetails?.35f:.396f,.156f);
            hint.rectTransform.sizeDelta=new Vector2(30.9f,jointDetails?13.8f:5.5f);
            UpdateReviewGuide(playback,card,guide);
            scope.text = demo?"Simulation  /  Virtual drawing":"Original recording  /  Tip path: FK estimate";
            saveText.text = demo?"Demo":isClip?"Local clip":"Bundled";
            seekLine.gameObject.SetActive(!adjusting); SeekHandle.gameObject.SetActive(!adjusting);
            float fraction = (float)(playback.Elapsed/Math.Max(.0001,playback.Duration));
            SeekHandle.localPosition = new Vector3(Mathf.Lerp(SeekStartX,SeekEndX,fraction),SeekY,SeekZ-.007f);
            SeekHandle.localScale=pressed=="Seek"?new Vector3(.016f,.042f,.014f):new Vector3(.012f,.035f,.011f);
            bool band=!adjusting && playback.HasRange;
            rangeBand.gameObject.SetActive(band);
            if (band)
            {
                float left=Mathf.Lerp(SeekStartX,SeekEndX,(float)(playback.RangeStart/playback.Duration));
                float right=Mathf.Lerp(SeekStartX,SeekEndX,(float)(playback.RangeEnd/playback.Duration));
                rangeBand.localPosition=new Vector3((left+right)/2,SeekY,SeekZ-.004f);
                rangeBand.localScale=new Vector3(right-left,.009f,.006f);
            }
            foreach (HandButton button in Buttons)
            {
                bool visible = ShowButton(button) && (button.Id!="Record live" || returnToLive) &&
                    (button.Id!="Simulation" || !returnToLive) && (button.Id!="Record more" || !returnToLive);
                if(button.Id=="Review moment 0" || button.Id=="Review moment 1")
                {
                    int index=button.Id=="Review moment 0"?0:1;
                    visible &= card!=null && Notes?.CardId==card.id && Notes.Count>index;
                    if(visible)button.Label.text=Notes.Label(index);
                }
                if(button.Id=="Review retry")visible &= card!=null && Notes?.CardId==card.id && Notes.CanRetry;
                button.Surface.gameObject.SetActive(visible); button.Label.gameObject.SetActive(visible);
                button.Enabled = visible && !session.Suspended;
                if (button.Id == "Record play") button.Label.text=ActionAtFront(playback) switch {
                    FrontAction.Pause=>"Pause",FrontAction.ReplayMoment=>"Replay moment",FrontAction.SaveMoment=>"Save this moment",_=>"Play range"};
                if (button.Id=="Record notes demo") button.Enabled &= Notes?.Bundle!=null;
                if (button.Id=="Record tools") button.Label.text=reviewTools||shelf?"Controls":"Review tools";
                if (button.Id=="Record more") button.Label.text=extras?"Back":"More";
                if (button.Id=="Record speed") button.Label.text=$"Speed {playback.Speed:0.##}x";
                if (button.Id=="Record source") {button.Label.text=isClip?"Example":"My clip";button.Enabled &= hasClip || demo;}
                if (button.Id=="Record loop") button.Label.text=demo?"Draw again":"Meta loop";
                if (button.Id=="Record in") button.Enabled &= playback.Elapsed<playback.Duration;
                if (button.Id=="Record out") button.Enabled &= playback.Elapsed>playback.RangeStart;
                if (button.Id=="Record full") button.Enabled &= playback.HasRange;
                if (button.Id=="Record details") button.Label.text=jointDetails?"Hide details":"Details";
                if (button.Id=="Review library") button.Label.text=shelf?"Close reviews":"Saved reviews";
                if (button.Id=="Review tag") button.Label.text="Tag: "+tag;
                if (button.Id=="Review save") button.Enabled &= playback.HasRange;
                if (button.Id=="Review next") {button.Enabled &= cardCount>1;button.Label.text=cardCount>1?"Next card":"Next";}
                if (button.Id=="Review card")
                {
                    button.Enabled &= card!=null;
                    bool preview=card!=null && cardIcon.sharedMesh;
                    button.Label.transform.localPosition=button.Surface.localPosition+new Vector3(preview?.040f:0,0,-.014f);
                    button.Label.rectTransform.sizeDelta=new Vector2(preview?24.5f:32.6f,5);
                    string demoLabel=card?.runId==GhostLabApp.MetaLoopId?" · Demo":"";
                    string cardName=card?.id==BundledMotionReview.Id?"Example review":"Open "+card?.tag+demoLabel;
                    button.Label.text=card?.moment!=null?FormattableString.Invariant($"{card.moment.Title}\n{card.start:0.00}–{card.end:0.00}s · {card.tag}"):
                        card==null?"No saved review":$"{cardName}\n{card.start:0.0}–{card.end:0.0}s   ·   {card.speed:0.##}x";
                }
                if (visible) PaintButton(button);
            }
        }
        public void UpdatePresentation(Session session, string save, bool selected, bool hovered, bool handAvailable)
        {
            var task = session.Task; var draft = session.Draft;
            title.text = "GHOSTLAB  /  " + task.Title;
            saveText.text = save;
            scope.text = session.Draft.workState==WorkState.Previewing || session.Draft.workState==WorkState.Paused ||
                session.Draft.workState==WorkState.Completed ? "Simulation preview  /  Not executed" : "DemoArm  /  Virtual draft";
            Color color = session.Validation?.Result == CheckResult.Pass ? Teal : new Color(1,.65f,.32f);
            status.text = StateLabel(session);
            status.color = color;
            hint.text = session.Suspended ? "Session paused" :
                adjusting ? "Pinch a button to adjust your workbench" :
                session.Dragging ? "Raise or lower  /  Release to keep this draft" :
                draft.workState == WorkState.Previewing ? "Watch the transfer. You can rest your hands." :
                draft.workState == WorkState.Completed ? "Saved paths can be edited again" :
                !handAvailable ? "Show either hand  /  Pinch near a button or the glowing point" :
                draft.recoveredDraft ? "Recovered draft  /  Grab again or Undo" : "Pinch and lift the glowing point";
            if (!adjusting && !session.Suspended && !session.Draft.tutorialSeen && RecordedAvailable && !HasLocalClip)
                hint.text=Notes?.Bundle!=null?"Reach to Try motion notes. Touch thumb to index, then open.":"Reach to Review sample. Touch thumb to index, then open.";
            if(!session.Suspended && (HoverTarget!=null || pressed!=null))hint.text=GestureInstruction(false);
            Handle.localPosition = new Vector3(.35f, (float)draft.height, 0);
            float railTop=(float)draft.height+.04f;
            rail.localPosition=new Vector3(.35f,(railTop+.08f)/2,0);
            rail.localScale=new Vector3(.003f,(railTop-.08f)/2,.003f);
            Handle.localScale = Vector3.one*(selected ? .078f : hovered ? .075f : .07f);
            handleRenderer.sharedMaterial = session.CanEdit ? teal : metal;
            heightText.transform.localPosition = Handle.localPosition+new Vector3(.065f,0,-.015f);
            heightText.rectTransform.sizeDelta = new Vector2(10,4);
            heightText.text = (draft.height*100).ToString("0.0")+" cm";
            obstacle.localPosition = new Vector3((float)task.Obstacle.Center.X, (float)task.Obstacle.Center.Y,0);
            obstacle.localScale = new Vector3((float)task.Obstacle.Half.X*2,(float)task.Obstacle.Half.Y*2,.10f);
            bool showingMotion = session.IssueReplay || draft.workState == WorkState.Previewing || draft.workState == WorkState.Paused ||
                draft.workState == WorkState.Completed;
            Pose pose = session.Plan.EvaluateAt(showingMotion ? draft.elapsed : 0);
            arm.Show(pose);
            payload.localPosition = V(pose.Payload);
            Pose candidate = session.Plan.EvaluateAt(5.25);
            ghost.Root.gameObject.SetActive(!showingMotion && candidate.Result == CheckResult.Pass);
            if (candidate.Result == CheckResult.Pass) ghost.Show(candidate);
            bool issue = session.Validation != null && session.Validation.Result == CheckResult.Blocked;
            issueMarker.gameObject.SetActive(issue);
            if (issue)
            {
                Pose failed = session.Plan.EvaluateAt(session.Validation.FirstIssueTime);
                Point marker = session.Validation.Reason.StartsWith("Payload") ? failed.Payload : failed.Tcp;
                if (session.Validation.Reason.StartsWith("Upper arm")) marker = Point.Lerp(failed.Shoulder,failed.Elbow,.5);
                if (session.Validation.Reason.StartsWith("Forearm")) marker = Point.Lerp(failed.Elbow,failed.Wrist,.5);
                issueMarker.localPosition = V(marker);
            }
            foreach (HandButton button in Buttons)
            {
                // Live monitor appears only on headsets paired with the lab observer.
                bool visible = ShowButton(button) && (button.Id != "Live monitor" || LiveAvailable);
                button.Surface.gameObject.SetActive(visible); button.Label.gameObject.SetActive(visible);
                button.Enabled = visible && !session.Suspended && !session.Dragging;
                if (!visible) continue;
                if (button.Id == "Recorded run" || button.Id=="Meta loop") button.Enabled &= RecordedAvailable;
                if (button.Id=="Try motion notes")button.Enabled &= Notes?.Bundle!=null;
                if (button.Id == "Live monitor") button.Enabled &= LiveAvailable;
                string label = button.Id;
                if (button.Id=="Recorded run") label=HasLocalClip?"Recorded run":"Review sample";
                if (button.Id == "Preview")
                {
                    label = draft.workState == WorkState.Previewing ? "Pause" :
                        draft.workState == WorkState.Paused && !session.IssueReplay ? "Continue" :
                        session.Validation?.Result == CheckResult.Blocked ? "Show issue" : "Preview";
                    button.Enabled &= draft.workState != WorkState.Checking &&
                        draft.workState != WorkState.Completed &&
                        (session.Validation?.Result == CheckResult.Pass || session.Validation?.Result == CheckResult.Blocked) &&
                        !session.IssueReplay;
                }
                if (button.Id == "Undo" || button.Id == "Reset path") button.Enabled &= session.CanEdit;
                if (button.Id == "Undo") button.Enabled &= draft.recoveredDraft || draft.undo.Count > 0;
                button.Label.text = label;
                PaintButton(button);
            }
        }
        public void UpdatePath(CompiledTrajectory plan)
        {
            var points = new List<Vector3>();
            for (int i = 0; i <= 120; i++)
            {
                Pose pose = plan.EvaluateAt(CompiledTrajectory.Duration*i/120.0);
                if (pose.Result != CheckResult.Pass) break;
                points.Add(V(pose.Tcp));
            }
            pathLine.positionCount = points.Count; pathLine.SetPositions(points.ToArray());
        }
        public void Place(Camera camera, Placement preferences)
        {
            Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
            if (forward.sqrMagnitude < .0001f) forward = Vector3.Cross(camera.transform.right, Vector3.up);
            forward.Normalize();
            Table.position = camera.transform.position + forward*(.50f+(float)preferences.distanceOffset)
                + Vector3.up*(-.43f+(float)preferences.heightOffset);
            Table.rotation = Quaternion.LookRotation(forward, Vector3.up);
            Table.localScale = Vector3.one*(float)preferences.displayScale;
            outsideSince = -1;
            FindTableControl.gameObject.SetActive(false);
            Debug.Log($"GhostLab table placed from head {camera.transform.position:F2}, front {forward:F2}, table {Table.position:F2}");
        }
        public void Recenter(Camera camera, Placement preferences)
        {
            Place(camera,preferences);
            centeredUntil = Time.unscaledTime + 1;
        }
        public void UpdateFindTable(Camera camera, bool allowed, bool held)
        {
            Vector3 middle = Table.TransformPoint(new Vector3(0,.22f,0));
            Vector3 towardTable = Vector3.ProjectOnPlane(Table.position-camera.transform.position,Vector3.up).normalized;
            bool facingUser = Vector3.Dot(Table.forward,towardTable) > .4f;
            if (!allowed || (facingUser && InView(camera,middle) && Vector3.Distance(middle,camera.transform.position) < 1.15f))
            {
                outsideSince = -1;
                if (!held) FindTableControl.gameObject.SetActive(false);
                return;
            }
            if (outsideSince < 0) outsideSince = Time.unscaledTime;
            if (Time.unscaledTime-outsideSince < 1.25f || held) return;
            if (!FindTableControl.gameObject.activeSelf || !InView(camera,FindTableControl.position))
            {
                FindTableControl.SetPositionAndRotation(camera.transform.TransformPoint(new Vector3(0,-.07f,.38f)),camera.transform.rotation);
                FindTableControl.gameObject.SetActive(true);
                outsideSince = Time.unscaledTime;
                Debug.Log("GhostLab Find table available");
            }
        }
        static bool InView(Camera camera, Vector3 world)
        {
            Vector3 screen = camera.WorldToViewportPoint(world);
            return screen.z > .04f && screen.x > -.08f && screen.x < 1.08f && screen.y > -.08f && screen.y < 1.08f;
        }
        public string Hit(Vector3 world)
        {
            if (FindTableControl.gameObject.activeSelf)
            {
                Vector3 p = FindTableControl.InverseTransformPoint(world);
                if (Mathf.Abs(p.x) <= .12f && Mathf.Abs(p.y) <= .049f && Mathf.Abs(p.z) <= .045f) return "Find table";
            }
            HandButton nearest=null; float best=float.PositiveInfinity;
            Vector3 local=Table.InverseTransformPoint(world);
            foreach (HandButton button in Buttons)
            {
                if (!button.Enabled) continue;
                Vector3 p = local-button.Surface.localPosition;
                if (Mathf.Abs(p.x) < button.Surface.localScale.x*.5f+ButtonReach && Mathf.Abs(p.y) < .027f+ButtonReach &&
                    Mathf.Abs(p.z) < .012f+ButtonReach && p.sqrMagnitude<best) {nearest=button;best=p.sqrMagnitude;}
            }
            if (nearest!=null) return nearest.Id;
            if (recordedMode)
            {
                if (!adjusting && (OnSeekHandle(world) || (local.x>=SeekStartX-.015f && local.x<=SeekEndX+.015f &&
                    Mathf.Abs(local.y-SeekY)<.034f && Mathf.Abs(local.z-SeekZ)<.04f))) return "Seek";
                return null;
            }
            if (liveMode) return null;
            if (Vector3.Distance(world, Handle.position) <= HandleRadius*Table.lossyScale.x) return "Height";
            return null;
        }
        // Direct touch. Depth is measured from a button's front face toward the back, negative in front.
        // The visible plate is under 1 cm thick and nothing stops a real finger, so a push usually goes
        // well past the plate between two hand-tracking samples. Pushes therefore count up to PokeThrough.
        public const float PokeReach = .08f, PokeThrough = .10f;
        // The enabled button whose face the fingertip is in front of, within PokeReach. Arms a press.
        public string PokeTarget(Vector3 world, out float depth)
        {
            depth = float.NegativeInfinity;
            Vector3 local = Table.InverseTransformPoint(world);
            HandButton best = null;
            foreach (HandButton button in Buttons)
            {
                if (!button.Enabled) continue;
                Vector3 p = local-button.Surface.localPosition;
                if (Mathf.Abs(p.x) > button.Surface.localScale.x*.5f || Mathf.Abs(p.y) > .027f) continue;
                float d = p.z+.012f;
                if (d < -PokeReach || d >= 0) continue;
                if (best == null || d > depth) { best = button; depth = d; }
            }
            return best?.Id;
        }
        // Depth of the fingertip for one armed button, allowing a small sideways margin while pushing.
        public bool PokeDepth(string id, Vector3 world, float margin, out float depth)
        {
            depth = float.NegativeInfinity;
            HandButton button = null;
            foreach (HandButton candidate in Buttons) if (candidate.Id == id) { button = candidate; break; }
            if (button == null || !button.Enabled) return false;
            Vector3 p = Table.InverseTransformPoint(world)-button.Surface.localPosition;
            if (Mathf.Abs(p.x) > button.Surface.localScale.x*.5f+margin || Mathf.Abs(p.y) > .027f+margin) return false;
            depth = p.z+.012f;
            return depth >= -PokeReach && depth <= PokeThrough;
        }
        public bool OnSeekHandle(Vector3 world) => Vector3.Distance(world,SeekHandle.position)<=.04f*Table.lossyScale.x;
        public void TrackPointer(int hand,string target,bool closed,int owner)
        {
            pointerTargets[hand]=target;pointerClosed[hand]=closed;pointerOwner=owner;
            RefreshPointers();
        }
        public void TrackPoke(int hand,bool pointing,string target,bool held)
        {
            pokePoses[hand]=pointing;pokeTargets[hand]=target;pokeHeld[hand]=held;
            RefreshPointers();
        }
        void RefreshPointers()
        {
            if(pointerOwner>=0)guideHand=pointerOwner;
            else if(PointerTarget(guideHand)==null)
                guideHand=PointerTarget(0)!=null?0:PointerTarget(1)!=null?1:UsesPokePointer(0)?0:UsesPokePointer(1)?1:guideHand;
            foreach(HandButton b in Buttons)b.Hovered=pointerOwner>=0?b.Id==pointerTargets[pointerOwner]:
                b.Id==PointerTarget(0) || b.Id==PointerTarget(1);
        }
        public void ClearPointers()
        {
            Array.Clear(pointerTargets,0,2);Array.Clear(pointerClosed,0,2);pointerOwner=-1;
            Array.Clear(pokeTargets,0,2);Array.Clear(pokePoses,0,2);Array.Clear(pokeHeld,0,2);
            foreach(HandButton b in Buttons)b.Hovered=false;
        }
        string GestureInstruction(bool byCards)
        {
            if(UsesPokePointer(guideHand))
            {
                if(pokeHeld[guideHand])return "Pressed. Pull your finger back\nbefore the next press.";
                if(pokeTargets[guideHand]!=null)return "Ready to press. Push your fingertip\nthrough the lit button.";
                return "Point at a button from the front.\nMove the fingertip dot onto its face.";
            }
            if(pressed=="Seek")return "Keep fingers together to slide.\nOpen to leave the marker here.";
            if(pressed=="Height")return "Keep fingers together to lift.\nOpen to set the height.";
            if(pressed!=null)
            {
                if(HoverTarget!=pressed)return "Off the button. Open to cancel.";
                return pressed.StartsWith("Review moment ",StringComparison.Ordinal)?"Pinch held. Open your fingers\nhere to jump to this time.":"Pinch held. Open your fingers\nhere to select.";
            }
            if(HoverTarget!=null && pointerClosed[guideHand])return "Open your fingers first.\nThen pinch on the lit control.";
            if(HoverTarget=="Seek")return "Touch thumb to index on the marker.\nHold and slide, then open.";
            if(HoverTarget=="Height")return "Touch thumb to index on the handle.\nHold and lift, then open.";
            if(HoverTarget!=null)return "Button lit. Touch thumb to index,\nthen open over the button.";
            return byCards?"Press a time with your index finger.\nOr pinch and release on the time.":"Move the white dot onto a button.\nTouch thumb to index, then open.";
        }
        public static Vector3 V(Point p) => new Vector3((float)p.X,(float)p.Y,0);
        static string StateLabel(Session session)
        {
            if (session.Validation == null) return "Checking path";
            if (session.Draft.workState == WorkState.Completed) return "Motion complete";
            if (session.Draft.workState == WorkState.Previewing) return session.IssueReplay ? "Showing the first issue" : "Preview";
            if (session.Draft.workState == WorkState.Paused) return "Paused  /  "+session.Notice;
            switch(session.Validation.Result)
            {
                case CheckResult.Pass: return "Ready to preview";
                case CheckResult.Blocked: return "Path blocked  /  "+session.Validation.Reason;
                case CheckResult.Unreachable: return "Out of reach";
                case CheckResult.JointLimit: return "Joint limit";
                case CheckResult.Discontinuous: return "Joint speed limit";
                default: return "Path check unresolved";
            }
        }
        void OnDestroy()
        { if(cardIcon && cardIcon.sharedMesh) Destroy(cardIcon.sharedMesh); foreach (Mesh plate in plates.Values) Destroy(plate); foreach (Material material in materials) if (material) Destroy(material); if(pressTone) Destroy(pressTone); if(releaseTone) Destroy(releaseTone); if(savedTone) Destroy(savedTone); }

        public sealed class HandButton
        {
            public readonly string Id;
            public readonly Transform Surface;
            public readonly Renderer Face;
            public readonly TextMeshPro Label;
            public readonly bool Placement;
            public readonly bool Recorded;
            public readonly bool Live;
            public readonly bool Tools;
            public bool Enabled, Hovered;
            public HandButton(string id, Transform surface, TextMeshPro label, bool placement, bool recorded = false, bool live=false,bool tools=false)
            { Id=id; Surface=surface; Face=surface.GetComponent<Renderer>(); Label=label; Placement=placement; Recorded=recorded; Live=live; Tools=tools; }
        }
        sealed class ArmView
        {
            public readonly Transform Root;
            readonly Transform upper, fore, tool, shoulder, elbow, wrist, leftFinger, rightFinger;
            public ArmView(WorkbenchView view, Transform parent, Material link, Material joint, Material detail, string name)
            {
                Root=new GameObject(name).transform; Root.SetParent(parent,false);
                view.Solid("Base",PrimitiveType.Cylinder,Root,new Vector3(0,.045f,0),new Vector3(.05f,.045f,.05f),link);
                upper=view.Solid("Upper link",PrimitiveType.Cylinder,Root,default,Vector3.one,link);
                fore=view.Solid("Fore link",PrimitiveType.Cylinder,Root,default,Vector3.one,link);
                tool=view.Solid("Tool",PrimitiveType.Cylinder,Root,default,Vector3.one,detail);
                shoulder=view.Solid("Shoulder",PrimitiveType.Sphere,Root,default,Vector3.one*.035f,joint);
                elbow=view.Solid("Elbow",PrimitiveType.Sphere,Root,default,Vector3.one*.03f,joint);
                wrist=view.Solid("Wrist",PrimitiveType.Sphere,Root,default,Vector3.one*.024f,joint);
                leftFinger=view.Solid("Left jaw",PrimitiveType.Cube,Root,default,new Vector3(.009f,.016f,.01f),detail);
                rightFinger=view.Solid("Right jaw",PrimitiveType.Cube,Root,default,new Vector3(.009f,.016f,.01f),detail);
            }
            public void Show(Pose pose)
            {
                Connect(upper,pose.Shoulder,pose.Elbow,.024f);
                Connect(fore,pose.Elbow,pose.Wrist,.024f);
                Connect(tool,pose.Wrist,pose.Tcp,.016f);
                shoulder.localPosition=V(pose.Shoulder); elbow.localPosition=V(pose.Elbow); wrist.localPosition=V(pose.Wrist);
                float gap=(float)(.025-.013*pose.Grip);
                leftFinger.localPosition=V(pose.Tcp)+new Vector3(-gap,-.004f,0);
                rightFinger.localPosition=V(pose.Tcp)+new Vector3(gap,-.004f,0);
            }
            static void Connect(Transform link, Point from, Point to, float thickness)
            {
                Vector3 a=V(from),b=V(to);
                link.localPosition=(a+b)/2; link.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
                link.localScale=new Vector3(thickness,(b-a).magnitude/2,thickness);
            }
        }
    }
}
