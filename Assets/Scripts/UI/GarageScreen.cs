using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightShift
{
    public partial class Screens
    {
        static readonly (string id, string label)[] WorkshopTabs =
            {("body","Build"),("paint","Finish"),("design","Designs"),("up","Tuning"),("crew","Crew")};
        static readonly string[] BodyNames={"T-42 Dispatch","Vesper","Breakwater"};
        static readonly string[] FrontNames={"Factory","Street splitter","Split-beam aero"};
        static readonly string[] SideNames={"Factory","Light rail","Armoured sill"};
        static readonly string[] RearNames={"Factory","Touring diffuser","Lift diffuser"};
        static readonly string[] RoofNames={"Taxi sign","Flush cap","Relay antenna"};
        static readonly string[] WingNames={"Factory","Clean deck","Sweep wing"};
        static readonly string[] WheelNames={"Factory discs","Alloy six","Turbine twelve"};
        static readonly string[] PaintNames={"Silver dispatch","Canal teal","Oxblood","Solid lacquer"};
        static readonly Color RailEdge=new(.65f,.76f,.79f,.65f);
        Text garageStatus, referenceName;
        int garageSlot, confirmOverwrite=-1;

        public void Garage(string tab = "body",string say = null)
        {
            if (Array.FindIndex(WorkshopTabs,x=>x.id==tab)<0) tab="body";
            bool entering=!GarageStudio.I || !GarageStudio.I.gameObject.activeSelf;
            Hud.I.Show(false);
            var view=Screen("none",true);
            var studio=GarageStudio.Open();
            if (entering) confirmOverwrite=-1;
            Game.I.state=Game.State.Menu;
            var design=Save.D.Design;
            Cab.I.ApplyWorkshopDesign(design);
            var menu=NewMenu(view);
            menu.numbers=false;
            menu.back=LeaveWorkshop;

            var frame=UI.Node(view,"Workshop perimeter",new(.5f,.5f),Vector2.zero,Vector2.zero);
            frame.anchorMin=Vector2.zero; frame.anchorMax=Vector2.one;
            UI.Img(frame,new Color(.65f,.79f,.81f,.48f),new(0,0),new(41,35),new(1,163));
            UI.Img(frame,new Color(.65f,.79f,.81f,.48f),new(0,0),new(41,35),new(382,1));
            var header=UI.Node(view,"Workshop masthead",new(0,1),new(57,-50),new(632,160));
            var headInk=DispatchDrawing.Attach(header,"Workshop masthead glass");
            headInk.Gradient(new Color(.018f,.034f,.049f,.95f),new Color(.017f,.03f,.04f,.08f),
                new(0,0),new(630,0),new(630,102),new(590,142),new(0,142));
            headInk.Stroke(RailEdge,1,new(0,132),new(0,12),new(12,0),new(266,0));
            UI.Slashes(header,new(19,-29),UI.Amber,.92f);
            UI.Lbl(header,"// Glassline motor works",new(0,1),new(71,-19),new(485,22),UI.Amber,size:14,track:.20f);
            UI.Txt(header,"MOSS & DAUGHTERS",UI.Disp,65,UI.Paper,TextAnchor.MiddleLeft,new(0,1),new(17,-47),new(570,70));
            referenceName=UI.Txt(header,"",UI.Mono,15,UI.Paper,TextAnchor.MiddleLeft,new(0,1),new(20,-114),new(525,22),track:.09f);

            var panel=UI.Node(view,"Workshop controls",new(1,1),new(-48,-52),new(535,850),new(1,1));
            var panelInk=DispatchDrawing.Attach(panel,"Clipped workshop console");
            panelInk.Gradient(new Color(.039f,.067f,.083f,.94f),new Color(.026f,.042f,.054f,.95f),
                new(18,0),new(535,0),new(535,822),new(507,850),new(0,850),new(0,18));
            panelInk.Stroke(RailEdge,1,new(0,85),new(0,18),new(18,0),new(535,0),new(535,822),new(507,850),new(0,850),new(0,743));
            panelInk.Stroke(UI.Amber,2,new(0,52),new(0,18),new(18,0),new(128,0));
            panelInk.Stroke(new Color(.57f,.69f,.73f,.56f),1,new(21,109),new(515,109));
            UI.Lbl(panel,"Service console",new(0,1),new(22,-19),new(296,25),UI.Paper,size:15,track:.20f);
            UI.Txt(panel,$"¢{Save.D.scrap}   REP {Save.D.rep}",UI.Mono,13,UI.Cyan,TextAnchor.UpperRight,new(1,1),new(-22,-20),new(206,24),new(1,1),.05f);
            for (int index=0;index<WorkshopTabs.Length;index++)
            {
                var item=WorkshopTabs[index];
                AddControl(menu,panel,item.label,new(0,1),new(22+index*99,-57),new(94,34),
                    ()=>Garage(item.id),tab==item.id,13);
            }

            float y=-147;
            void Section(string label)
            {
                UI.Lbl(panel,label,new(0,1),new(24,y),new(488,21),UI.Cyan,size:13,track:.17f);
                y-=38;
            }
            void Stepper(string label,string[] options,Func<int> read,Action<int> change)
            {
                var row=UI.Node(panel,label,new(0,1),new(23,y),new(491,52));
                UI.Img(row,UI.Hair,new(0,0),Vector2.zero,new(491,1));
                UI.Txt(row,label,UI.Body,17,UI.Paper,TextAnchor.MiddleLeft,new(0,.5f),new(3,0),new(178,46),new(0,.5f));
                var value=UI.Txt(row,options[read()],UI.Mono,14,UI.Gold,TextAnchor.MiddleCenter,new(.5f,.5f),new(58,0),new(192,42));
                void Cycle(int direction)
                {
                    int next=(read()+direction+options.Length)%options.Length;
                    change(next);
                    value.text=options[next];
                    UpdateWorkshopDesign();
                }
                AddControl(menu,row,"−",new(0,.5f),new(159,0),new(38,34),()=>Cycle(-1),false,16);
                AddControl(menu,row,"+",new(1,.5f),new(-3,0),new(38,34),()=>Cycle(1),false,16);
                y-=58;
            }
            void ColorField(string label,Func<string> get,Action<string> change)
            {
                var row=UI.Node(panel,label,new(0,1),new(23,y),new(491,51));
                UI.Img(row,UI.Hair,new(0,0),Vector2.zero,new(491,1));
                UI.Txt(row,label,UI.Body,17,UI.Paper,TextAnchor.MiddleLeft,new(0,.5f),new(3,0),new(215,42),new(0,.5f));
                var sample=UI.Img(row,CabDesign.ColorOf(get()),new(0,.5f),new(240,0),new(36,29),new(0,.5f));
                Field(row,get(),7, value=>
                {
                    string color=CabDesign.Hex(value,get());
                    change(color);
                    sample.color=CabDesign.ColorOf(color);
                    UpdateWorkshopDesign();
                    return color;
                },new(286,-7),new(201,37),InputField.CharacterValidation.None);
                y-=58;
            }

            if (tab=="body")
            {
                Section("Chassis and exterior");
                Stepper("Body shell",BodyNames,()=>design.body,n=>design.body=n);
                Stepper("Front module",FrontNames,()=>design.nose,n=>design.nose=n);
                Stepper("Side skirts",SideNames,()=>design.side,n=>design.side=n);
                Stepper("Rear module",RearNames,()=>design.tail,n=>design.tail=n);
                Stepper("Roof equipment",RoofNames,()=>design.roof,n=>design.roof=n);
                Stepper("Rear wing",WingNames,()=>design.wing,n=>design.wing=n);
                Stepper("Wheel design",WheelNames,()=>design.rims,n=>design.rims=n);
            }
            else if (tab=="paint")
            {
                Section("Paint, alloy and lighting");
                Stepper("Livery",PaintNames,()=>design.livery,n=>design.livery=n);
                ColorField("Body paint · HEX",()=>design.paint,n=>design.paint=n);
                ColorField("Alloy tint · HEX",()=>design.trim,n=>design.trim=n);
                ColorField("Lighting tint · HEX",()=>design.light,n=>design.light=n);
                var percentages=new string[21];
                for (int i=0;i<percentages.Length;i++) percentages[i]=(i*5)+"%";
                Stepper("Clearcoat",percentages,()=>Mathf.RoundToInt(design.gloss*20),n=>design.gloss=n/20f);
                Stepper("Metallic",percentages,()=>Mathf.RoundToInt(design.metal*20),n=>design.metal=n/20f);
                Stepper("Underglow level",percentages,()=>Mathf.RoundToInt(design.glow*20),n=>design.glow=n/20f);
            }
            else if (tab=="design")
            {
                Section("Design library");
                Field(panel,design.name,28,value=>
                {
                    design.name=value.Trim();
                    UpdateWorkshopDesign();
                    return design.name;
                },new(24,y),new(485,41),InputField.CharacterValidation.None);
                y-=57;
                for(int i=0;i<BodyNames.Length;i++)
                {
                    int preset=i;
                    AddControl(menu,panel,BodyNames[i],new(0,1),new(24+i*163,y),new(151,44),()=>
                    {
                        Save.D.cabDesign=CabDesign.Preset(preset);
                        UpdateWorkshopDesign();
                        Garage("design","Factory design applied.");
                    },false,13);
                }
                y-=76;
                Section("Saved builds");
                for(int i=0;i<SaveData.WorkshopSlots;i++)
                {
                    int slot=i;
                    var stored=Save.D.ReadDesignSlot(i);
                    var entry=AddControl(menu,panel,stored==null?$"Slot {i+1} · Empty":$"{i+1} / {stored.name}",
                        new(0,1),new(24,y),new(485,46),()=>{garageSlot=slot;confirmOverwrite=-1;Garage("design");},garageSlot==i,13);
                    entry.label.resizeTextForBestFit=true;
                    entry.label.resizeTextMinSize=10;
                    entry.label.resizeTextMaxSize=14;
                    y-=54;
                }
                int selected=garageSlot;
                var saved=Save.D.ReadDesignSlot(selected);
                var load=AddControl(menu,panel,"Load slot",new(0,1),new(24,y-12),new(219,47),()=>
                {
                    if (saved==null) return;
                    Save.D.cabDesign=saved.Copy();
                    confirmOverwrite=-1;
                    UpdateWorkshopDesign();
                    Garage("design","Saved design loaded.");
                },false,14);
                load.disabled=saved==null;
                load.Refresh();
                AddControl(menu,panel,confirmOverwrite==selected?"Confirm overwrite":"Save to slot",new(0,1),new(254,y-12),new(255,47),()=>
                {
                    if (saved!=null && confirmOverwrite!=selected)
                    {
                        confirmOverwrite=selected;
                        Garage("design","Confirm to replace the selected design.");
                        return;
                    }
                    Save.D.SaveDesignSlot(selected);
                    Save.Write();
                    confirmOverwrite=-1;
                    Garage("design","Design saved.");
                },true,14);
            }
            else if (tab=="up")
            {
                Section("Mechanical upgrades");
                foreach(var item in D.Arr("UPGRADES"))
                {
                    string id=D.S(item,"id");
                    string label=D.S(item,"name");
                    int level=Save.D.Up(id), max=(int)D.F(item,"max");
                    var costs=D.L(D.G(item,"cost"));
                    bool full=level>=max;
                    int price=full?0:(int)(double)costs[level];
                    string tail=full?"MAX":$"¢{price}";
                    AddControl(menu,panel,$"{label}   {level}/{max}   {tail}",new(0,1),new(24,y),new(487,48),()=>
                    {
                        if(full || Save.D.scrap<price) {garageStatus.text=full?"Upgrade complete.":"Insufficient scrap.";return;}
                        Save.D.scrap-=price;
                        Save.D.SetUp(id,level+1);
                        Save.Write();
                        Garage("up",MossUp.TryGetValue(id,out var note)?note:"Upgrade installed.");
                    },false,15);
                    y-=56;
                }
            }
            else
            {
                Section("Ride-along crew");
                foreach(var item in D.Arr("CREW"))
                {
                    string id=D.S(item,"id");
                    bool open=Save.D.CrewUnlocked(id);
                    var entry=AddControl(menu,panel,open?D.S(item,"name"):"Locked",new(0,1),new(24,y),new(487,66),()=>
                    {
                        if(!open){garageStatus.text=$"Requires {(int)D.F(item,"rep")} reputation.";return;}
                        Save.D.crew=id;
                        Save.Write();
                        Garage("crew",MossCrew.TryGetValue(id,out var note)?note:"Crew assigned.");
                    },Save.D.crew==id,17);
                    entry.label.rectTransform.anchoredPosition+=new Vector2(58,10);
                    UI.Profile(entry.transform,Portraits.Story(id)??Portraits.Get(id),new(0,1),new(12,-6),new(52,53));
                    UI.Lbl(entry.transform,open?D.S(item,"role"):($"Requires {(int)D.F(item,"rep")} rep"),
                        new(0,0),new(81,7),new(350,17),UI.Dim,TextAnchor.LowerLeft,10,new(0,0));
                    y-=74;
                }
            }

            garageStatus=UI.Txt(panel,say??(MossTab.TryGetValue(tab,out var line)?line:"Select a part to preview it on the cab."),
                UI.Body,14,UI.Dim,TextAnchor.LowerLeft,new(0,0),new(24,22),new(486,68),new(0,0),line:1.13f);
            var cameras=UI.Node(view,"Workshop camera controls",new(0,0),new(65,73),new(565,68),new(0,0));
            UI.Lbl(cameras,"Preview angle",new(0,1),new(2,8),new(334,20),UI.Cyan,size:12,track:.18f);
            var angleNames=new[]{"Front","Profile","Rear"};
            var angleButtons=new Btn[angleNames.Length];
            for(int i=0;i<angleButtons.Length;i++)
            {
                int angle=i;
                angleButtons[i]=AddControl(menu,cameras,angleNames[i],new(0,0),new(i*111,0),new(103,41),()=>
                {
                    studio.View(angle);
                    for(int k=0;k<angleButtons.Length;k++)
                    {
                        angleButtons[k].primary=k==angle;
                        angleButtons[k].Refresh();
                    }
                },angleNames[i]==studio.AngleName,13);
            }
            AddControl(menu,view,"Back",new(1,0),new(-414,42),new(112,49),LeaveWorkshop,false,16);
            AddControl(menu,view,"Start the night  →",new(1,0),new(-48,42),new(343,49),()=>
            {
                ExitWorkshop();
                Flash();
                Game.I.NewNight(0);
            },true,17);
            menu.Select(menu.items[Array.FindIndex(WorkshopTabs,x=>x.id==tab)]);
            UpdateWorkshopDesign(false);
        }

        static Btn AddControl(Menu menu,Transform parent,string text,Vector2 anchor,Vector2 at,Vector2 size,Action call,bool primary,int fontSize)
        {
            var button=UI.Button(parent,text,anchor,at,size,call,primary,fontSize:fontSize);
            button.bare=!primary;
            button.refreshGarage=true;
            if (size.x <= 115)
            {
                var label = button.label.rectTransform;
                label.anchorMin = label.anchorMax = label.pivot = new Vector2(.5f,.5f);
                label.anchoredPosition = Vector2.zero;
                label.sizeDelta = size - new Vector2(9,4);
                button.label.alignment = TextAnchor.MiddleCenter;
            }
            menu.Add(button);
            button.Refresh();
            return button;
        }

        static void Field(Transform parent,string value,int maximum,Func<string,string> commit,
            Vector2 at,Vector2 size,InputField.CharacterValidation validation)
        {
            var frame=UI.Img(parent,new Color(.09f,.14f,.17f,.97f),new(0,1),at,size);
            frame.sprite=UI.DispatchPlate;
            frame.type=Image.Type.Sliced;
            frame.raycastTarget=true;
            var text=UI.Txt(frame.transform,value,UI.Mono,15,UI.Paper,TextAnchor.MiddleLeft,new(0,.5f),new(13,0),
                new(size.x-23,size.y-6),new(0,.5f));
            var field=frame.gameObject.AddComponent<InputField>();
            field.targetGraphic=frame;
            field.textComponent=text;
            field.text=value;
            field.characterLimit=maximum;
            field.characterValidation=validation;
            field.lineType=InputField.LineType.SingleLine;
            field.onEndEdit.AddListener(result=>field.SetTextWithoutNotify(commit(result)));
        }

        void UpdateWorkshopDesign(bool persist=true)
        {
            var design=Save.D.Design;
            if (referenceName) referenceName.text=design.name.ToUpperInvariant()+"   //   "+BodyNames[design.body].ToUpperInvariant();
            if (Cab.I) Cab.I.ApplyWorkshopDesign(design);
            if (persist) Save.Write();
        }

        void ExitWorkshop()
        {
            EventSystem.current?.SetSelectedGameObject(null);
            UpdateWorkshopDesign();
            GarageStudio.Close();
        }

        void LeaveWorkshop()
        {
            ExitWorkshop();
            Title();
        }

        internal bool VerifyGarageBuildForCapture()
        {
            if (referenceName == null || !GarageStudio.I) return false;
            var edited=CabDesign.Preset(1);
            edited.name="Night Courier";
            edited.paint="#A8C4D4";
            edited.wing=1;
            Save.D.cabDesign=edited;
            UpdateWorkshopDesign();
            Save.D.SaveDesignSlot(0);
            Save.D.cabDesign=CabDesign.Preset(2);
            Cab.I.ApplyWorkshopDesign(Save.D.Design);
            Save.D.cabDesign=Save.D.ReadDesignSlot(0);
            UpdateWorkshopDesign();
            var restored=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(Save.D));
            var legacy=JsonUtility.FromJson<SaveData>(@"{""livery"":2,""scrap"":91}");
            bool restoresBuild=restored.Design.body==1 && restored.Design.paint=="#A8C4D4" && restored.Design.wing==1;
            bool restoresSlots=restored.ReadDesignSlot(0)?.paint=="#A8C4D4" && restored.ReadDesignSlot(1)==null;
            bool restoresLegacy=legacy.Design.livery==2 && legacy.scrap==91;
            Debug.Log($"[Workshop QA] active build round trip={restoresBuild}, design slots={restoresSlots}, legacy livery={restoresLegacy}");
            Garage("design",restoresBuild && restoresSlots && restoresLegacy ? "Saved design loaded." : "Design restore check failed.");
            return restoresBuild && restoresSlots && restoresLegacy;
        }
    }
}
