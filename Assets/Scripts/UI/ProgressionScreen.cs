using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift
{
    public partial class Screens
    {
        static readonly Vector2 UpperLeft = new(0,1);
        static readonly Color ConsoleEdge = new(.60f,.73f,.76f,.46f);

        internal static void ConsoleGlass(RectTransform panel, Color signal)
        {
            float w=panel.sizeDelta.x, h=panel.sizeDelta.y;
            // Neon Edge panel: near-black glass, two cut corners, a red hairline, a heavy red tab top-left, a cyan tick bottom-right
            var glass=DispatchDrawing.Attach(panel,"Dispatch glass");
            Vector2[] outline={new(0,14),new(14,0),new(w,0),new(w,h-26),new(w-26,h),new(0,h)};
            glass.Gradient(new(.035f,.042f,.058f,.95f),new(.016f,.02f,.03f,.93f),outline);
            glass.Stroke(new Color(1f,.36f,.31f,.55f),1,outline[0],outline[1],outline[2],outline[3],outline[4],outline[5],outline[0]);
            glass.Stroke(UI.Amber,3,new(0,Mathf.Min(40,h)),outline[0],outline[1],new(Mathf.Min(96,w),0));
            glass.Stroke(UI.Cyan,2,new(w-60,h),new(w-26,h),new(w,h-26));
            for(int k=0;k<3;k++) glass.Face(UI.Amber,new(w-14-k*9,6),new(w-8-k*9,6),new(w-12-k*9,12),new(w-18-k*9,12));
        }

        internal static RectTransform Console(Transform host,string name,Vector2 anchor,Vector2 pos,Vector2 size,Color signal,Vector2? pivot=null)
        {
            var panel=UI.Node(host,name,anchor,pos,size,pivot);
            ConsoleGlass(panel,signal);
            return panel;
        }

        static void ConsoleHeader(RectTransform host,string channel,string title,string detail)
        {
            UI.Slashes(host,new(29,-29),UI.Amber,.85f);
            UI.Lbl(host,channel,UpperLeft,new(76,-21),new(670,22),UI.Amber,size:14,track:.21f);
            UI.Txt(host,title.ToUpperInvariant(),UI.Disp,68,UI.Paper,TextAnchor.UpperLeft,UpperLeft,new(25,-48),new(Mathf.Min(850,host.sizeDelta.x-49),80));
            if (!string.IsNullOrEmpty(detail))
                UI.Txt(host,detail,UI.Body,19,UI.Dim,TextAnchor.UpperLeft,UpperLeft,new(28,-129),new(Mathf.Min(878,host.sizeDelta.x-55),75));
        }

        static Btn ConsoleAction(Transform host,string label,Vector2 anchor,Vector2 pos,Vector2 size,Action call,bool primary=false,Vector2? pivot=null)
        {
            var button=UI.Button(host,label,anchor,pos,size,call,primary,pivot,16);
            button.refreshGarage=true;
            button.Refresh();
            return button;
        }

        static Btn ConsoleCard(Transform host,Vector2 pos,Vector2 size,Action call)
        {
            var card=UI.Button(host,"",UpperLeft,pos,size,call);
            card.consoleCard=true;
            card.rule=UI.Img(card.transform,UI.Amber,new(0,0),new(19,0),new(size.x-40,2));
            card.Refresh();
            return card;
        }

        public void DistrictCard(string th,int idx,int quota,Mod mod,Action done)
        {
            var screen=Screen("left");
            var page=Console(screen,"District briefing",new(0,.5f),new(84,0),new(778,672),UI.Amber,new(0,.5f));
            ConsoleHeader(page,$"Dispatch  //  Chapter {idx+1:00}",D.ThemeName(th),D.ThemeBlurb(th));
            UI.Img(page,UI.Hair,UpperLeft,new(27,-239),new(724,1));
            Stat(page,"Quota","¢"+quota,UI.Amber,UpperLeft,new(30,-276));
            Stat(page,"Shift",$"{Mathf.RoundToInt(Run.I.shiftNow/60)} min",UI.Paper,UpperLeft,new(258,-276));
            Stat(page,"Landing pads",Run.I.fares.pads.Count.ToString(),UI.Paper,UpperLeft,new(474,-276));
            if (mod!=null)
            {
                var condition=Console(page,"Local conditions",UpperLeft,new(26,-381),new(727,117),UI.Cyan);
                UI.Lbl(condition,mod.name,UpperLeft,new(23,-20),new(680,23),UI.Amber,size:14);
                UI.Txt(condition,mod.desc,UI.Body,19,UI.Paper,TextAnchor.UpperLeft,UpperLeft,new(23,-50),new(675,56));
            }
            NewMenu(screen).Add(ConsoleAction(page,"Start driving  →",new(0,0),new(28,28),new(256,54),
                ()=>{Sfx.Play("chime",.6f); Clear(); done();},true,new(0,0)));
            Game.I.Orbit("district");
        }

        public void Pit(RunState run,List<Mod> offers,List<Deal> deals,Action<Mod,Deal> onDone)
        {
            const int repairCost=40;
            Mod picked=null;
            Deal deal=null;
            var screen=Screen("dispatch");
            var deck=Console(screen,"Mobile pit",new(.5f,.5f),Vector2.zero,new(1240,796),UI.Amber);
            ConsoleHeader(deck,"Glassline motor works  //  Field service","Moss's mobile pit","Pick one upgrade. The Owl's deals are optional.");
            var wallet=Console(deck,"Workshop wallet",new(1,1),new(-26,-30),new(326,96),UI.Cyan,new(1,1));
            var balance=UI.Txt(wallet,"",UI.Num,25,UI.Amber,TextAnchor.MiddleLeft,UpperLeft,new(17,-40),new(105,36));
            var condition=UI.Txt(wallet,"",UI.Num,25,UI.Paper,TextAnchor.MiddleLeft,UpperLeft,new(129,-40),new(94,36));
            UI.Lbl(wallet,"Cash",UpperLeft,new(17,-20),new(92,20),UI.Dim,size:12);
            UI.Lbl(wallet,"Hull",UpperLeft,new(129,-20),new(92,20),UI.Dim,size:12);
            UI.Lbl(wallet,"Masks",UpperLeft,new(235,-20),new(80,20),UI.Dim,size:12);
            UI.Txt(wallet,run.masks.ToString(),UI.Num,25,UI.Paper,TextAnchor.MiddleLeft,UpperLeft,new(235,-40),new(74,36));
            var menu=NewMenu(screen,true);
            var parts=new List<Btn>();
            var dealsButtons=new List<Btn>();
            var tags=run.Tags;
            UI.Img(deck,UI.Hair,UpperLeft,new(27,-169),new(1186,1));
            const float gap=14, start=27, area=1186;
            float partWidth=(area-gap*(Mathf.Max(1,offers.Count)-1))/Mathf.Max(1,offers.Count);
            for (int i=0;i<offers.Count;i++)
            {
                var offer=offers[i];
                var tagColor=UI.Hex(Catalog.TagCol.TryGetValue(offer.tag,out var hex)?hex:"#ff965c");
                var card=ConsoleCard(deck,new(start+i*(partWidth+gap),-193),new(partWidth,223),null);
                UI.Lbl(card.transform,$"{i+1:00}  //  {offer.tag}",UpperLeft,new(19,-19),new(partWidth-37,23),tagColor,size:13,track:.17f);
                UI.Img(card.transform,UI.Hair,UpperLeft,new(19,-52),new(partWidth-38,1));
                UI.Txt(card.transform,offer.name.ToUpperInvariant(),UI.Disp,39,UI.Paper,TextAnchor.UpperLeft,UpperLeft,new(17,-64),new(partWidth-35,50));
                UI.Txt(card.transform,offer.desc,UI.Body,18,UI.Paper,TextAnchor.UpperLeft,UpperLeft,new(19,-120),new(partWidth-38,64));
                if (Catalog.Set(offer.tag)!=null)
                {
                    int count=Mathf.Min(3,(tags.TryGetValue(offer.tag,out var prior)?prior:0)+1);
                    UI.Lbl(card.transform,$"{Catalog.SetName(offer.tag)}  {count}/3",UpperLeft,new(19,-186),new(partWidth-38,19),
                        count==3?UI.Amber:UI.Dim,size:11);
                }
                card.onClick=()=>
                {
                    picked=offer;
                    foreach(var part in parts) { part.toggled=part==card; part.Refresh(); }
                };
                parts.Add(menu.Add(card));
            }
            var owl=Console(deck,"The Owl's deals",UpperLeft,new(27,-449),new(1186,231),UI.Amber);
            var portrait=UI.Profile(owl,Portraits.Story("salesman")??Portraits.Get("salesman"),UpperLeft,new(18,-19),new(115,161));
            UI.TraceCorners(portrait.transform,115,161,UI.Amber);
            UI.Lbl(owl,"The Owl  //  Seller of second chances",UpperLeft,new(152,-18),new(990,21),UI.Amber,size:13,track:.13f);
            UI.Txt(owl,"“Everything's for sale, sugar. Especially the things that aren't yours.”",UI.Body,18,UI.Paper,
                TextAnchor.UpperLeft,UpperLeft,new(152,-47),new(998,37));
            float dealWidth=(1008-gap*(Mathf.Max(1,deals.Count)-1))/Mathf.Max(1,deals.Count);
            for(int i=0;i<deals.Count;i++)
            {
                var offer=deals[i];
                var card=ConsoleCard(owl,new(152+i*(dealWidth+gap),-93),new(dealWidth,110),null);
                UI.Txt(card.transform,offer.name,UI.Mono,17,UI.Paper,TextAnchor.UpperLeft,UpperLeft,new(17,-15),new(dealWidth-35,24));
                UI.Txt(card.transform,"+  "+offer.boon,UI.Body,17,UI.Cyan,TextAnchor.UpperLeft,UpperLeft,new(17,-46),new(dealWidth-35,26));
                UI.Txt(card.transform,"−  "+offer.cost.TrimStart('−','-'),UI.Body,17,UI.Mag,TextAnchor.UpperLeft,UpperLeft,new(17,-73),new(dealWidth-35,28));
                card.onClick=()=>
                {
                    deal=deal==offer?null:offer;
                    foreach(var other in dealsButtons) { other.toggled=deal!=null&&other==card; other.Refresh(); }
                };
                dealsButtons.Add(menu.Add(card));
            }
            var repair=ConsoleAction(deck,$"Repair 1 hull  /  ¢{repairCost}",new(1,0),new(-252,35),new(284,51),null,false,new(1,0));
            void Wallet()
            {
                balance.text="¢"+run.cash;
                condition.text=$"{run.hull}/{run.hullMax}";
                repair.disabled=run.cash<repairCost||run.hull>=run.hullMax;
                repair.Refresh();
            }
            repair.onClick=()=>{run.cash-=repairCost; run.hull++; Sfx.Play("coin"); Wallet();};
            menu.Add(repair);
            menu.Add(ConsoleAction(deck,"Continue  →",new(1,0),new(-27,35),new(207,51),
                ()=>{Clear(); onDone(picked,deal);},true,new(1,0)));
            Wallet();
            Game.I.Orbit("garage");
        }

        public void RouteMap(RunState run,List<(string th,Mod mod)> choices,Action<(string th,Mod mod)> onPick)
        {
            var screen=Screen("dispatch");
            var deck=Console(screen,"Route dispatch",new(.5f,.5f),Vector2.zero,new(1240,758),UI.Amber);
            ConsoleHeader(deck,"Astra municipal dispatch  //  Route board","The night's route",
                choices.Count>1?"Two districts are calling. Choose where the cab goes next.":"One district is open. Confirm the next leg.");
            var rail=DispatchDrawing.Attach(deck,"District timeline");
            int next=run.di+1;
            for(int i=0;i<run.order.Length;i++)
            {
                float x=45+i*236;
                var tint=i<=next?UI.Amber:ConsoleEdge;
                if(i+1<run.order.Length) rail.Stroke(i<next?UI.Amber:ConsoleEdge,1,new(x+11,204),new(x+227,204));
                rail.Face(tint,new(x,198),new(x+6,204),new(x,210),new(x-6,204));
                var name=i==next&&choices.Count>1?"Choose district":run.order[i]!=null?D.ThemeName(run.order[i]):"Pending";
                UI.Lbl(deck,$"{i+1:00}  /  {name}",UpperLeft,new(x,-223),new(238,25),tint,size:12,track:.13f);
            }
            var menu=NewMenu(screen,true);
            const float cardWidth=577, cardHeight=391;
            for(int i=0;i<choices.Count;i++)
            {
                var choice=choices[i];
                float x=choices.Count==1?(1240-cardWidth)/2:27+i*608;
                var card=ConsoleCard(deck,new(x,-287),new(cardWidth,cardHeight),()=>{Flash(); Clear(); onPick(choice);});
                UI.Lbl(card.transform,$"District  //  {next+1:00}",UpperLeft,new(25,-23),new(520,24),UI.Cyan,size:13,track:.19f);
                UI.Txt(card.transform,D.ThemeName(choice.th).ToUpperInvariant(),UI.Disp,51,UI.Paper,TextAnchor.UpperLeft,UpperLeft,new(22,-54),new(526,64));
                UI.Img(card.transform,UI.Hair,UpperLeft,new(25,-127),new(527,1));
                UI.Txt(card.transform,D.ThemeBlurb(choice.th),UI.Body,21,UI.Paper,TextAnchor.UpperLeft,UpperLeft,new(25,-150),new(525,88));
                if(choice.mod!=null)
                {
                    UI.Lbl(card.transform,choice.mod.name,UpperLeft,new(25,-251),new(525,23),UI.Amber,size:13);
                    UI.Txt(card.transform,choice.mod.desc,UI.Body,18,UI.Dim,TextAnchor.UpperLeft,UpperLeft,new(25,-281),new(525,55));
                }
                UI.Lbl(card.transform,"Set course  →",new(0,0),new(25,21),new(525,23),UI.Paper,TextAnchor.LowerLeft,13,new(0,0),.14f);
                menu.Add(card);
            }
            Game.I.Orbit("district");
        }
    }
}
