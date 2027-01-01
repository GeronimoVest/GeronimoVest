using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Collections.Generic;
partial class Bridge {
    sealed class Dashboard : Form {
        static readonly Color ink=Color.FromArgb(13,13,13),card=Color.FromArgb(30,30,30),soft=Color.FromArgb(55,55,55),accent=Color.FromArgb(255,215,0),muted=Color.FromArgb(189,189,189),amber=Color.FromArgb(255,221,85);
        readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
        readonly List<Panel> pages=new List<Panel>();
        readonly List<Button> nav=new List<Button>(),previews=new List<Button>();
        readonly List<Meter> meters=new List<Meter>();
        readonly bool testing;
        Label status,percent,stats,state,help,audioInfo,directInfo,profileNote,saveState;
        Label handReadout,exportNote,latency;
        Button previewSevere,audible;Label severeState;
        Button justHands,rushMode,heartMode,packMode,holsterMode,face,faceTest;Label headInfo;
        Button guardMode,reviewMode,snapMode,firmMode,dynamicMode,strictMode,rawMode;
        readonly List<Button> hands=new List<Button>(),slots=new List<Button>();
        readonly string[] handKeys={"auto","L","R"};
        Label[] values=new Label[4];
        Button minus,plus,pause,swap,sounds,side,exit,launch,echo,shots,flash,handling,direction,grip;
        ComboBox names; Button weapons; readonly ContextMenuStrip weaponMenu=new ContextMenuStrip(); readonly string[] weaponLabels={"Auto","Pistol","SMG","Rifle","Shotgun","Precision","Suppressed"};
        ListBox history;
        int selected;
        long launchAfter,dirtyAt=-1;
        string saved="",lastHistory=null;
        static Font Face(float size,bool bold=false){return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
        Label Line(Control parent,string text,int x,int y,int w,int h,float size,Color color,bool bold=false){
            var l=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),Font=Face(size,bold),ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
            parent.Controls.Add(l);return l;
        }
        Panel Box(Control parent,int x,int y,int w,int h,Color bg){
            var p=new Panel{Bounds=new Rectangle(x,y,w,h),BackColor=bg};parent.Controls.Add(p);return p;
        }
        Button Btn(Control p,string text,int x,int y,int w,Action click,bool main=false,int h=39){
            var b=new Button{Text=text,Bounds=new Rectangle(x,y,w,h),BackColor=main?accent:soft,ForeColor=main?ink:Color.White,FlatStyle=FlatStyle.Flat,Font=Face(14,true),Cursor=Cursors.Hand};
            b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>{click();if(!IsDisposed)UpdateView();};p.Controls.Add(b);return b;
        }
        Panel Page(string title,string desc){
            int i=pages.Count;
            var b=Btn(this,"   "+title,18,96+i*30,169,()=>Switch(i),false,29);
            b.TextAlign=ContentAlignment.MiddleLeft;b.Font=Face(15,true);nav.Add(b);
            var p=Box(this,205,99,711,441,card);pages.Add(p);
            Line(p,title,22,13,title=="Pulse && pack"?236:420,33,22,Color.White,true);
            Line(p,desc,23,47,667,25,14,muted);
            return p;
        }
        void Switch(int index){
            selected=index;
            for(int j=0;j<pages.Count;j++){
                pages[j].Visible=j==index;nav[j].BackColor=j==index?accent:ink;nav[j].ForeColor=j==index?ink:muted;
            }
            if(index==6)RefreshProfiles();
        }
        sealed class Meter:Control {
            string key;
            readonly Label label;
            public Meter(string id,Label value){
                key=id;label=value;DoubleBuffered=true;TabStop=true;Cursor=Cursors.Hand;
                AccessibleName=id+(id=="retrigger"?" milliseconds":" percentage");AccessibleRole=AccessibleRole.Slider;
            }
            public void BindEvent(string id){
                key=id;label.Text="";AccessibleName=id+" percentage";Sync();
            }
            public void Sync(){
                if(key=="retrigger")Enabled=dynamicBlast;
                string s=key=="retrigger"?(dynamicBlast?(12*Gain(key)/100)*10:960)+" ms":Gain(key)+"%";if(label.Text==s)return;
                label.Text=s;AccessibleDescription=s;Invalidate();
            }
            protected override void OnPaint(PaintEventArgs e){
                int min=MinimumGain(key),w=Width-20;
                int x=10+(Gain(key)-min)*w/(MaxGain(key)-min);
                var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using(var dim=new SolidBrush(soft))using(var on=new SolidBrush(Enabled?accent:soft)){
                    g.FillRectangle(dim,10,16,w,5);g.FillRectangle(on,10,16,x-10,5);
                    if(!Enabled)return;
                    if(MaxGain(key)>=100)g.FillRectangle(Brushes.White,10+(100-min)*w/(MaxGain(key)-min),13,1,11);
                    g.FillEllipse(on,x-7,11,14,14);
                }
                if(Focused)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Color.White,card);
            }
            protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
            protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
            void MoveTo(int x){
                int min=MinimumGain(key);
                if(key=="retrigger")SetGain(key,((6+(int)Math.Round((x-10)*12.0/(Width-20)))*100+11)/12);
                else SetGain(key,min+5*(int)Math.Round((x-10)*(MaxGain(key)-min)/(5.0*(Width-20))));
                Sync();
            }
            protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Capture=true;Focus();MoveTo(e.X);}}
            protected override void OnMouseMove(MouseEventArgs e){if(Capture&&e.Button==MouseButtons.Left)MoveTo(e.X);}
            protected override void OnMouseUp(MouseEventArgs e){Capture=false;}
            protected override bool IsInputKey(Keys keyData){return keyData==Keys.Left||keyData==Keys.Right||base.IsInputKey(keyData);}
            protected override void OnKeyDown(KeyEventArgs e){
                if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right){
                    int step=e.KeyCode==Keys.Left?-1:1;
                    SetGain(key,key=="retrigger"?((12*Gain(key)/100+step)*100+11)/12:Gain(key)+step*5);
                    Sync();e.Handled=true;
                }
            }
        }
        void Row(Control p,int y,string caption,string key,string preview){
            Line(p,caption,23,y,177,37,15,Color.White,true);
            var label=Line(p,"",514,y,75,37,15,accent,true);label.TextAlign=ContentAlignment.MiddleCenter;
            var m=new Meter(key,label){Bounds=new Rectangle(199,y,311,37)};p.Controls.Add(m);meters.Add(m);m.Sync();
            if(preview!=null)previews.Add(Btn(p,"Test",594,y+2,94,()=>{if(!testing&&detected&&!paused)Preview(preview);},false,33));
        }
        void TestSide(Control p,int x,string gun,string hand,string text){
            previews.Add(Btn(p,text,x,269,158,()=>{
                if(!testing&&detected&&!paused)QueueCue(gun,hand,"Preview");
            }));
        }
        static void Highlight(List<Button> group,string value){
            foreach(Button b in group){
                bool selected=(string)b.Tag==value;
                b.BackColor=selected?accent:soft;b.ForeColor=selected?ink:Color.White;
            }
        }
        readonly List<Panel> eventBoxes=new List<Panel>();
        readonly Dictionary<Panel,string> eventKeys=new Dictionary<Panel,string>();
        readonly List<Button> filters=new List<Button>();
        readonly List<Label> eventNames=new List<Label>();
        readonly List<Meter> eventLevels=new List<Meter>();
        static readonly string[] eventsList={
          "Fire|Rifle|rifle","Fire|Pistol|pistol","Gear|Backpack|pack",
          "Body|Heartbeat|injury","Gear|Holster|holster","Impact|Door kick|kick",
          "Body|Incoming hit|hit","Blast|Explosion|blast","Fire|Stock|stock",
          "Fire|SMG|smg","Fire|Shotgun|shotgun","Fire|Precision|precision",
          "Fire|Suppressed|suppressed","Fire|Support|support","Gear|Reload|reload",
          "Gear|Slide|slide","Gear|Optic|optic","Gear|Pickup|pickup",
          "Impact|Bump|bump","Impact|Grab|grab","Body|Bullet whiz|whiz","Body|Pulse rush|rush",
          "Blast|Nearby|near","Blast|Bang|bang","Blast|Flashbang|flashbang"
        };
        Label pageInfo;Button backPage,nextPage;
        string filterName="All";int batch;
        void ShowEvents(string filter,int page){
            var entries=Array.FindAll(eventsList,v=>filter=="All"||v.StartsWith(filter+"|"));
            filterName=filter;batch=Math.Max(0,Math.Min(page,(entries.Length-1)/9));
            pageInfo.Text=entries.Length+" events    /    "+(batch+1)+" of "+((entries.Length+8)/9);
            backPage.Enabled=batch>0;nextPage.Enabled=(batch+1)*9<entries.Length;
            foreach(var b in filters){b.BackColor=b.Text==filter?accent:soft;b.ForeColor=b.Text==filter?ink:Color.White;}
            eventKeys.Clear();
            for(int i=0;i<9;i++){
                var box=eventBoxes[i];int index=batch*9+i;
                box.Visible=index<entries.Length;if(index>=entries.Length)continue;
                string[] row=entries[index].Split('|');
                eventKeys[box]=row[2];eventNames[i].Text=row[1];eventLevels[i].BindEvent(row[2]);
            }
        }
        void EventBoard(){
            var p=Page("Event haptics","Drag a level to tune that event. Test sends a real vest pulse. Zero mutes the effect.");
            foreach(string group in new[]{"All","Fire","Gear","Body","Impact","Blast"}){
                string key=group;filters.Add(Btn(p,group,22+filters.Count*112,76,104,()=>ShowEvents(key,0),false,30));
            }
            for(int i=0;i<9;i++){
                var box=Box(p,22+i%3*225,115+i/3*91,216,83,ink);eventBoxes.Add(box);
                eventNames.Add(Line(box,"",11,4,137,34,16,Color.White,true));
                previews.Add(Btn(box,"Test",147,8,59,()=>{string key;
                    if(!testing&&detected&&!paused&&eventKeys.TryGetValue(box,out key))Preview(key=="pack"?"stow":key);
                },false,27));
                var label=Line(box,"",159,42,55,31,14,accent,true);
                var meter=new Meter("rifle",label){Bounds=new Rectangle(4,39,151,37)};
                box.Controls.Add(meter);meters.Add(meter);eventLevels.Add(meter);
            }
            pageInfo=Line(p,"",25,389,300,40,14,muted,true);
            backPage=Btn(p,"Previous",450,393,112,()=>ShowEvents(filterName,batch-1),false,32);
            nextPage=Btn(p,"Next",574,393,114,()=>ShowEvents(filterName,batch+1),false,32);
            ShowEvents("All",0);
        }
        void ExportJournal(){
            if(testing)return;
            try{
                using(var dialog=new SaveFileDialog{Title="Export recent events",Filter="Text log (*.txt)|*.txt",FileName="TAVRVest-1.0.2-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt",RestoreDirectory=true}){
                    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                    string[] rows=History();
                    if(rows.Length==0){exportNote.Text="No events yet.";return;}
                    Array.Reverse(rows);
                    WriteConfig(dialog.FileName,"TAVR Vest 1.0.2   "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz")+Environment.NewLine
                        +"Local time | Source | Event | Result and bridge delay"+Environment.NewLine+String.Join(Environment.NewLine,rows)+Environment.NewLine);
                    exportNote.Text="Exported "+rows.Length+" recent events.";
                }
            }catch(Exception ex){exportNote.Text=ex.Message;}
        }
        ComboBox Combo(Control p,int x,int y,int w,bool editable){
            var cb=new ComboBox{Bounds=new Rectangle(x,y,w,36),Font=Face(17),DropDownStyle=editable?ComboBoxStyle.DropDown:ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=soft,ForeColor=Color.White,MaxLength=40};
            p.Controls.Add(cb);return cb;
        }
        readonly NativeOverride session=new NativeOverride();
        bool verified,blocked;
        long nextCheck;
        string overrideStatus="";
        void CheckSession(){
            if(!session.Active || blocked || Now<nextCheck)return;
            nextCheck=Now+1000;
            if(!game){
                if(Now>launchAfter+70000&&!verified&&!NativeOverride.Running()){
                    session.Dispose();launchAfter=0;overrideStatus="Launch timed out. Native plug-in released.";
                }
                return;
            }
            try{
                if(NativeOverride.NativeLoaded())throw new IOException("Native plug-in loaded.");
                if(ready&&detected)gameConfirmed=true;
                if(!verified&&ready&&live&&detected){
                    verified=true;
                    paused=false;
                    Note("Override","Native plug-in absent","Custom output enabled",Now);
                }
            }catch(Exception e){
                connectTaps=gameConfirmed=false;paused=true;blocked=true;
                overrideStatus="Override stopped. "+e.Message;
                Note("Override","Paused",e.Message,Now);
            }
        }
        void ToggleFeedback(){
            if(!testing&&paused&&!verified&&MessageBox.Show(this,"Manual mode does not stop the native plug-in. Only continue if native events are muted. For automatic override, use the launch button instead. Enable manual output?","Manual haptics",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            connectTaps=false;handsOnly=false;paused=!paused;
        }
        void Launch(){
            if(testing||game||ready||Now<launchAfter)return;
            try{
                overrideStatus="";
                if(!handsOnly){
                    gameConfirmed=false;connectTaps=true;paused=true;SyncHands();
                    if(!detected)throw new IOException("Open bHaptics Player and connect the vest before using automatic override.");
                    session.Begin();
                    verified=blocked=false;
                }
                using(var request=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("steam://rungameid/2314160"){UseShellExecute=true})){}
                launchAfter=Now+20000;
            }catch(Exception ex){
                session.Dispose();paused=true;overrideStatus="Launch stopped. "+ex.Message;
                MessageBox.Show(this,ex.Message+" No automatic override was applied. For native vest output select Enable hands only.","Steam launch");
            }
        }
        public Dashboard(bool test=false){
            testing=test||mock;
            if(!testing)LoadStartupSettings();else {paused=true;gripAssist=true;}
            saved=CurrentConfig();
            Text="TAVR Vest  /  Tactical Assault VR  1.0.2";BackColor=ink;ForeColor=Color.White;DoubleBuffered=true;
            AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(938,654);
            FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
            Line(this,"TAVR VEST",24,16,177,36,26,Color.White,true);
            Line(this,"VEST BRIDGE   /   1.0.2",26,50,174,22,12,accent,true);
            status=Line(this,"",226,17,291,30,18,Color.White,true);
            saveState=Line(this,"",227,49,297,22,13,muted);
            Line(this,"MASTER",538,28,70,32,12,muted,true);
            minus=Btn(this,"− 5",610,24,58,()=>strength=Math.Max(10,strength-5));
            percent=Line(this,"",669,24,74,39,19,accent,true);percent.TextAlign=ContentAlignment.MiddleCenter;
            plus=Btn(this,"+ 5",744,24,58,()=>strength=Math.Min(85,strength+5));
            pause=Btn(this,"",812,24,104,ToggleFeedback);
            Box(this,22,84,894,1,soft);
            var p=Page("Connection","Keep bHaptics Player open. Launch below to block the native plug-in for this session.");
            string[] names1={"PLAYER","VEST","OPENXR","GAME"};
            for(int i=0;i<4;i++){
                var tile=Box(p,23+i*169,85,158,73,soft);
                Line(tile,names1[i],12,7,138,22,12,muted,true);
                values[i]=Line(tile,"",12,30,140,32,15,accent,true);
            }
            state=Line(p,"",23,174,663,31,18,Color.White,true);
            help=Line(p,"",23,207,663,46,15,muted);
            audioInfo=Line(p,"",23,263,663,28,15,Color.White);
            directInfo=Line(p,"",23,296,663,28,15,Color.White);
            sounds=Btn(p,"",23,344,320,()=>enabled=!enabled);
            swap=Btn(p,"",356,344,332,()=>flip=!flip);
            justHands=Btn(p,"",23,392,205,()=>handsOnly=!handsOnly,false,34);
            Line(p,"App: left then right shoulder. Game: 3 + 1 over the heart.",244,392,450,34,14,muted);
            p=Page("Weapons","Auto uses Rifle if unknown. Firm stock adds 40% to stock taps only.");
            firmMode=Btn(p,"",457,13,231,()=>firmStock=!firmStock,false,33);firmMode.BringToFront();
            weapons=Btn(p,"",23,77,203,()=>weaponMenu.Show(weapons,0,weapons.Height),true);
            weaponMenu.Font=Face(16,true);weaponMenu.ShowCheckMargin=true;weaponMenu.ShowImageMargin=false;
            for(int k=0;k<weaponKeys.Length;k++){
                int index=k;
                var item=new ToolStripMenuItem(weaponLabels[index]);
                item.Click+=(s,e)=>{weapon=weaponKeys[index];UpdateView();};
                weaponMenu.Items.Add(item);
            }
            shots=Btn(p,"",238,77,217,()=>through=!through);
            side=Btn(p,"",466,77,222,()=>stockLeft=!stockLeft);
            string[] labels={"Pistol","SMG","Rifle","Shotgun","Precision","Suppressed","Stock tap","Rapid response"};
            for(int i=0;i<8;i++){string k=i<6?weaponKeys[i+1]:i==6?"stock":"rapid";Row(p,121+39*i,labels[i],k,i==7?null:k);}
            p=Page("Damage","Exact hit direction requires an external event feed. Flash assist estimates damage.");
            Row(p,86,"Incoming damage","hit","hit");Row(p,133,"Opposite panel","echo","hit");Row(p,180,"Bullet whiz","whiz","whiz");
            direction=Btn(p,"",23,239,212,()=>directional=!directional);
            echo=Btn(p,"",249,239,210,()=>echoOn=!echoOn);
            flash=Btn(p,"",472,239,216,()=>flashOn=!flashOn);
            Line(p,"Flash assist estimates hits from a red flash and game audio. Keep the game mirror visible in the foreground. No images are saved.",23,293,655,58,15,muted);
            Line(p,"Sound alone cannot locate a wound. No direct Unity adapter is included.",23,357,650,53,15,muted);
            p=Page("Interactions","Burst guard softens ambiguous audio blasts after repeated shots or a kick.");
            guardMode=Btn(p,"",457,13,231,()=>burstGuard=!burstGuard,false,33);guardMode.BringToFront();
            Row(p,83,"Door kick","kick","kick");Row(p,130,"Grab","grab","grab");Row(p,177,"Handling","handling","handling");
            Row(p,224,"Optic click","optic","optic");Row(p,271,"Steady chest","aim","aim");
            Row(p,318,"Belt pickup","pickup","pickup");handling=Btn(p,"",23,360,209,()=>light=!light);
            grip=Btn(p,"",246,360,210,()=>gripAssist=!gripAssist);snapMode=Btn(p,"",470,360,218,()=>stockAssist=!stockAssist);grip.AccessibleDescription="Estimates grip from OpenXR squeeze input. Unrelated objects can trigger a response.";Line(p,"Grip and snap are estimates. Other clicks can trigger a stock tap.",23,402,660,30,14,muted);
            p=Page("Explosions","Lower the threshold to detect quieter blasts. Shorten the retrigger interval for closer bursts.");
            dynamicMode=Btn(p,"",457,13,231,()=>dynamicBlast=!dynamicBlast,false,33);
            dynamicMode.BringToFront();
            Row(p,77,"Close blast","blast","hotblast");Row(p,116,"Nearby blast","near","near");
            Row(p,155,"Bang","bang","bang");Row(p,194,"Flashbang","flashbang","flashbang");
            Row(p,233,"Pressure","pressure",null);Row(p,272,"Rebound","rebound",null);
            Row(p,311,"Decay","decay",null);Row(p,350,"Audio threshold","threshold",null);
            Row(p,389,"Retrigger interval","retrigger",null);


            p=Page("Diagnostics","Newest first. A sent frame confirms submission to Player, not physical feedback.");
            reviewMode=Btn(p,"",457,13,231,()=>saveReview=!saveReview,false,33);reviewMode.BringToFront();
            reviewMode.AccessibleDescription="Save the last session log locally when the bridge closes.";
            Line(p,"TIME                         SOURCE                    EVENT                    RESULT  /  DELAY",24,83,660,28,13,accent,true);
            latency=Line(p,"",23,335,665,33,15,accent,true);
            history=new ListBox{Bounds=new Rectangle(23,119,665,211),IntegralHeight=false,BackColor=ink,ForeColor=Color.White,BorderStyle=BorderStyle.None,Font=new Font("Consolas",14,GraphicsUnit.Pixel),HorizontalScrollbar=true};p.Controls.Add(history);
            Btn(p,"Export log…",23,379,185,ExportJournal,true);
            exportNote=Line(p,"Save on exit keeps the last session log in the settings folder.",223,377,465,43,14,muted);
            p=Page("Profiles","Select a vest manually. Each slot starts with your current settings and saves changes separately.");
            foreach(string slot in new[]{"General","X40","Pro"}){
                string key=slot;
                var b=Btn(p,key=="General"?key:"TactSuit "+key,23+slots.Count*226,82,211,()=>{
                    if(testing)return;
                    try{SwitchSlot(key);saved=CurrentConfig();dirtyAt=-1;settingsError="";profileNote.Text="Active settings for "+key+" at "+strength+"% master.";}
                    catch(Exception ex){profileNote.Text=ex.Message;}
                });
                b.Tag=key;slots.Add(b);
            }
            Line(p,"NAMED SNAPSHOT",23,132,400,20,13,accent,true);
            names=Combo(p,23,156,666,true);
            Btn(p,"Save snapshot",23,201,209,()=>Profile(0),true);
            Btn(p,"Load profile",249,201,209,()=>Profile(1));
            Btn(p,"Delete profile",475,201,213,()=>Profile(2));
            profileNote=Line(p,"Type a new name to save, or pick a profile from the list.",23,244,665,43,15,muted);
            Box(p,23,291,665,1,soft);
            Btn(p,"Reset to defaults",23,323,209,()=>Profile(3));
            Line(p,"Restore 25% master strength and original controls. Named snapshots remain available.",255,307,431,69,15,muted);
            Line(p,testing?@"%LOCALAPPDATA%\TAVVest\1.0.0":configDir,23,389,664,34,13,muted);
            p=Page("Calibration","Choose the firing hand or use automatic detection. Tests bypass the hand lock.");
            for(int i=0;i<3;i++){
                string key=handKeys[i];
                var b=Btn(p,new[]{"Auto","Lock left","Lock right"}[i],23+i*226,83,211,()=>handMode=key);
                b.Tag=key;hands.Add(b);
            }
            handReadout=Line(p,"",23,129,665,32,15,accent,true);
            strictMode=Btn(p,"",23,170,327,()=>strictShots=!strictShots);
            rawMode=Btn(p,"",361,170,327,()=>rawHandling=!rawHandling);
            Line(p,"Trigger filtering can miss shots without input data. Raw rumble can double a pulse.",23,214,665,35,14,muted);
            TestSide(p,23,"pistol","L","Left pistol");TestSide(p,192,"pistol","R","Right pistol");
            TestSide(p,361,"rifle","L","Left rifle");TestSide(p,530,"rifle","R","Right rifle");
            Row(p,321,"Rear strength","rear",null);
            Line(p,"Start low. Check each shoulder and its matching back panel. If reversed, use Swap sides on Connection. Pistol rear feedback is lighter than rifle feedback.",23,365,665,61,15,muted);
            p=Page("Equipment","Grip assist estimates slide pulls. Other gear cues may require external events.");
            holsterMode=Btn(p,"",457,13,231,()=>holsterAssist=!holsterAssist,false,33);holsterMode.BringToFront();
            Row(p,75,"Support side","support","support");
            Row(p,118,"Magazine seat","reload","reload");
            Row(p,161,"Slide or bolt","slide","slide");
            Row(p,204,"Weapon bump","bump","bump");
            Row(p,245,"Holster thump","holster","holster");
            Box(p,23,282,664,1,soft);
            face=Btn(p,"",23,297,211,()=>faceOn=!faceOn);
            headInfo=Line(p,"",245,298,225,37,14,accent,true);
            faceTest=Btn(p,"Test face tap",479,297,209,()=>{if(!testing&&faceOn&&headPresent)Preview("nvg");});
            Line(p,"Enable per session. A green transition in the foreground game mirror estimates goggles down. Other green scenes can trigger a brief facial pulse.",23,347,664,72,15,muted);
            p=Page("Pulse && pack","Sustained red edges and repeated low game thumps strengthen the left heartbeat.");
            heartMode=Btn(p,"",458,13,230,()=>injuryOn=!injuryOn,false,33);heartMode.BringToFront();
            Row(p,79,"Injury pulse","injury","injury");
            Row(p,120,"Near-miss rush","rush","rush");
            rushMode=Btn(p,"",268,13,180,()=>rushOn=!rushOn,false,33);rushMode.BringToFront();
            severeState=Line(p,"",23,158,273,31,14,amber,true);
            audible=Btn(p,"",305,158,203,()=>extraSound=!extraSound,false,30);
            previewSevere=Btn(p,"Test severe",520,158,168,()=>{if(!testing&&detected&&!paused)QueueCue("injury","L","Preview",160);},false,30);
            Line(p,"Over the shoulder",23,195,370,32,19,Color.White,true);
            packMode=Btn(p,"",458,194,230,()=>packOn=!packOn,false,33);
            Row(p,239,"Backpack","pack",null);
            int pad=0;
            foreach(string action in new[]{"draw","stow"})foreach(string h in new[]{"L","R"}){
                string key=action,hand=h;
                previews.Add(Btn(p,(key=="draw"?"Draw ":"Stow ")+(h=="L"?"left":"right"),23+pad++*169,286,157,()=>{
                    if(!testing&&detected&&!paused)QueueCue(key,hand,"Preview");
                }));
            }
            Line(p,"Grip over the same shoulder to draw. Release there to stow. This checks movement, not inventory. Incompatible tracking can miss gestures.",23,340,660,75,15,muted);
            EventBoard();
            p=Page("Hands && gear","OpenXR estimates motion. Hand strength controls both controller vibration and added taps.");
            Row(p,82,"Controller hands","hands",null);
            Row(p,129,"Steady chest","aim","aim");
            Row(p,176,"Pull to back","pull","grab");
            Row(p,223,"Belt pockets","pickup","pickup");
            Row(p,270,"Charging handle","slide","slide");
            Box(p,23,321,664,1,soft);
            Line(p,"Hold steady for one second for a chest tap on the tracked side. Grip assist in Interactions controls vest gestures. Back strength scales the grab level. Test buttons pulse the vest only.",23,335,656,83,15,muted);
            Line(this,"Tests send real pulses",26,465,172,24,13,amber,true);
            Line(this,"100% = normal\n150% = 1.5× normal",26,493,170,47,14,muted);
            stats=Line(this,"",24,548,887,36,14,muted);
            exit=Btn(this,"Close bridge",20,590,167,Close);
            launch=Btn(this,"Start Tactical Assault VR",205,590,711,Launch,true);
            Switch(0);UpdateView();timer.Interval=150;
            timer.Tick+=(s,e)=>{
                // Close on the UI thread through the same path as Close bridge.
                if(gameExited && Enabled){Close();return;}
                UpdateView();
            };
            timer.Start();
        }
        void RefreshProfiles(){
            if(testing)return;
            try{
                string text=names.Text;names.Items.Clear();
                if(Directory.Exists(profileDir))foreach(var path in Directory.GetFiles(profileDir,"*.ini"))names.Items.Add(Path.GetFileNameWithoutExtension(path));
                names.Text=text;
            }catch(Exception e){profileNote.Text=e.Message;}
        }
        void Profile(int action){
            if(testing)return;
            try{
                string name=names.Text.Trim(),path=action==3?"":ProfileFile(name);
                if(action==0&&File.Exists(path)||action>=2){
                    string question=action==3?"Restore defaults for current settings?":(action==2?"Delete ":"Replace ")+name+"?";
                    if(MessageBox.Show(this,question,"Profiles",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                }
                if(action==0){WriteConfig(path,CaptureSettings());profileNote.Text="Saved "+name;}
                else if(action==2){if(!File.Exists(path))throw new IOException("Select an existing profile.");File.Delete(path);names.Text="";profileNote.Text="Deleted "+name;}
                else{
                    ApplySettings(action==3?null:File.ReadAllText(path));
                    profileNote.Text=action==3?"Defaults restored.":"Loaded "+name;
                }
                RefreshProfiles();
            }catch(Exception e){profileNote.Text=e.Message;}
        }
        void Persist(bool closing){
            if(testing)return;
            var data=CurrentConfig();
            if(data==saved){dirtyAt=-1;return;}
            if(dirtyAt<0)dirtyAt=Now;
            if(!closing&&Now-dirtyAt<350)return;
            try{WriteConfig(configFile,data);saved=data;dirtyAt=-1;settingsError="";}
            catch(Exception e){settingsError="Save failed. "+e.Message;dirtyAt=Now+3000;}
        }
        public void UpdateView(){
            Persist(false);if(!testing){CheckSession();SyncHands();}
            pause.Enabled=!session.Active||verified&&!blocked;justHands.Enabled=paused&&!session.Active;justHands.Text=handsOnly?"Stop hands only":"Enable hands only";
            status.Text=handsOnly?"Hands only":failure!=null?"Bridge stopped":paused?(connectTaps?"Gameplay paused":"Feedback paused"):player;
            saveState.Text=settingsError!=""?settingsError:dirtyAt>=0?"Saving changes…":vestSlot+"   /   Saved locally";
            Highlight(hands,handMode);Highlight(slots,vestSlot);
            handReadout.Text=HandStatus();latency.Text=ShotStats();
            strictMode.Text="Require trigger for audio recoil "+(strictShots?"• On":"• Off");
            rawMode.Text="Allow raw rumble with audio "+(rawHandling?"• On":"• Off");
            dynamicMode.Text="Dynamic blasts "+(dynamicBlast?"• On":"• Off");
            saveState.ForeColor=settingsError!=""?amber:muted;
            values[0].Text=detected||player=="Pair a vest"||player=="Player connected"?"Connected":player;
            values[1].Text=detected?(recoveries>0?"Restored x"+recoveries:"Connected"):"Waiting";
            values[2].Text=live?"VR ready":ready?"Connected":"Waiting";
            values[3].Text=game?"Running":"Waiting";
            state.Text=handsOnly?"Controller adjustments active":failure!=null?"Bridge stopped":paused?"Vest feedback paused":game&&!ready?"Game detected":notice;
            help.Text=handsOnly?"Custom vest output is paused. Adjust controller strength in Hands && gear.":failure??(!detected?"Connect your vest in bHaptics Player. Keep this window open.":paused?"Mute native vest events first. Resume enables the bridge and controller adjustments.":live?"VR session started. Keep the bridge running during play.":ready?"Waiting for the VR session. Keep your headset awake.":game?"If this persists, restart TAV with this bridge open.":"Click Start TAV or launch from SteamVR.");
            if(overrideStatus.Length>0){state.Text="Automatic override unavailable";help.Text=overrideStatus;}
            else if(session.Active){
                state.Text=verified?(paused?"Override paused":"Custom haptics active"):"Native plug-in locked";
                help.Text=verified?"The game plug-in is excluded until exit. Restart without override for native effects.":"Waiting for the game, vest and OpenXR. Output starts after the native plug-in check.";
            }else if(!handsOnly&&paused){
                state.Text=game?"Existing session  /  native effects may be active":detected?"Automatic override ready":"Waiting for a vest";
                help.Text=game?"Exit the game. Reopen this bridge and launch with override for a fresh session.":!detected?"Open bHaptics Player and pair one vest. For controller feedback alone, choose Enable hands only.":"Launch with override to use custom haptics. If the game fails to start, close the bridge and relaunch normally.";
            }
            percent.Text=strength+"%";swap.Text=flip?"Restore sides":"Swap sides";pause.Text=paused?"Resume":"Pause";
            bool input=Now-Interlocked.Read(ref signalAt)<1200;
            audioInfo.Text=enabled?"Audio ON   /   "+(!game?"Waiting for game":paused?"Paused":!detected?"Waiting for vest":input?"Signal detected":sound=="Connected"?"No recent sound":sound)+"     /     Cues  "+Interlocked.Read(ref heard):"Audio OFF   /   Controller and optional game events only";
            directInfo.Text="Direct events   /   "+(Adapter?"Receiving":"No external feed")+"     /     Events  "+Interlocked.Read(ref directCount);
            flash.Text=flashOn?"Flash assist: On":"Flash assist: Off";
            handling.Text=light?"Handling: Light":"Handling: Full";grip.Text=gripAssist?"Grip assist: On":"Grip assist: Off";
            direction.Text=directional?"Direction: On":"Direction: Off";
            face.Text=faceOn?"NVG face tap: On":"NVG face tap: Off";
            headInfo.Text=headPresent?"Head detected":"Head not detected";
            faceTest.Enabled=faceOn&&headPresent&&detected&&!paused;
            bool strong=Now-Interlocked.Read(ref severeAt)<950&&!paused&&detected;
            severeState.Text=strong?"SEVERE   /   Heart thump":injuryOn&&enabled?"Severe injury   /   Audio + visual":"Severe injury   /   Off";
            severeState.ForeColor=strong?Color.Salmon:muted;
            audible.Text=extraSound?"Added sound: On":"Added sound: Off";
            previewSevere.Enabled=detected&&!paused;
            if(strong){status.Text="Severe injury";status.ForeColor=Color.Salmon;}else status.ForeColor=Color.White;
            rushMode.Text=rushOn?"Near miss: On":"Near miss: Off";heartMode.Text=injuryOn?"Heartbeat: On":"Heartbeat: Off";packMode.Text=packOn?"Backpack: On":"Backpack: Off";
            reviewMode.Text=saveReview?"Save on exit: On":"Save on exit: Off";
            guardMode.Text=burstGuard?"Burst guard: On":"Burst guard: Off";
            holsterMode.Text=holsterAssist?"Holster assist: On":"Holster assist: Off";
            snapMode.Text=stockAssist?"Snap assist: On":"Snap assist: Off";firmMode.Text=firmStock?"Firm stock: On":"Firm stock: Off";
            echo.Text=echoOn?"Hit echo: On":"Hit echo: Off";int index=Array.IndexOf(weaponKeys,weapon);weapons.Text="Weapon: "+weaponLabels[index]+"   ▼";foreach(ToolStripMenuItem item in weaponMenu.Items)item.Checked=item.Text==weaponLabels[index];shots.Text=through?"Front then back":"Front + back";
            launch.Enabled=!session.Active&&!checkingExit&&!game&&!ready&&Now>=launchAfter;
            launch.Text=checkingExit?"Checking game exit...":game?"TAV running  /  Bridge closes when the game exits":ready?"TAV running":session.Active?"Waiting for Tactical Assault VR...":Now<launchAfter?"Opening Steam...":handsOnly?"Start Tactical Assault VR   /   Native vest":"Launch Tactical Assault VR   /   Automatic override";
            sounds.Text=enabled?"Turn audio cues off":"Turn audio cues on";side.Text="Stock side: "+(stockLeft?"Left":"Right");
            stats.Text=String.Format("Rumble  {0}      Pulses sent  {1}      Last  /  {2}",Interlocked.Read(ref events),Interlocked.Read(ref sends),activity);
            foreach(var m in meters)m.Sync();
            foreach(var b in previews){b.Enabled=detected&&!paused;b.BackColor=b.Enabled?soft:Color.FromArgb(193,193,193);}
            if(selected==5){
                var rows=History()??new string[0];string top=rows.Length>0?rows[0]:"Waiting for the first event";
                if(lastHistory!=top){lastHistory=top;history.BeginUpdate();history.Items.Clear();if(rows.Length>0)history.Items.AddRange(rows);else history.Items.Add(top);history.EndUpdate();}
            }
        }
        protected override void Dispose(bool disposing){if(disposing){timer.Dispose();session.Dispose();weaponMenu.Dispose();Persist(true);}base.Dispose(disposing);}
        internal void CapturePages(){
            for(int i=0;i<pages.Count;i++){
                Switch(i);UpdateView();
                using(var img=new Bitmap(ClientSize.Width,ClientSize.Height)){
                    using(var g=Graphics.FromImage(img))g.Clear(BackColor);
                    CaptureChildren(this,img,Point.Empty,i);
                    img.Save(i==0?"Dashboard.png":"Dashboard-"+i+".png");
                }
            }
        }
        void CaptureChildren(Control root,Bitmap img,Point offset,int active){
            foreach(Control child in root.Controls){
                if(child is Panel && eventBoxes.Contains((Panel)child) && !eventKeys.ContainsKey((Panel)child))continue;
                if(child is Panel && pages.Contains((Panel)child) && child!=pages[active])continue;
                var bounds=child.Bounds;bounds.Offset(offset);child.CreateControl();child.DrawToBitmap(img,bounds);
                if(child is Panel)CaptureChildren(child,img,bounds.Location,active);
            }
        }
        internal void TestControls(){
            var method=typeof(Button).GetMethod("OnClick",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            foreach(var b in new[]{plus,minus,swap,sounds,side,echo,shots,flash,handling,pause,grip,direction})method.Invoke(b,new object[]{EventArgs.Empty});
            Check(strength==25 && flip && !enabled && stockLeft && !echoOn && through && flashOn && !light && !paused && !gripAssist && !directional);
            for(int j=0;j<pages.Count;j++){Switch(j);UpdateView();}
            ((ToolStripMenuItem)weaponMenu.Items[4]).PerformClick();SetGain("shotgun",145);
            method.Invoke(hands[1],new object[]{EventArgs.Empty});
            foreach(var b in new[]{strictMode,rawMode,dynamicMode,snapMode,firmMode})method.Invoke(b,new object[]{EventArgs.Empty});
            Check(!stockAssist&&!firmStock&&handMode=="L"&&strictShots&&rawHandling&&!dynamicBlast);
            SetGain("retrigger",5);SetGain("rear",85);
            Check(Gain("retrigger")==50);
            rushOn=injuryOn=packOn=false;burstGuard=false;saveReview=true;foreach(var group in filters){ShowEvents(group.Text,0);Check(eventKeys.Count>0);}
            ShowEvents("All",2);Check(eventKeys.Count==7);ShowEvents("All",0);Check(eventKeys.Count==9);
            var state1=CaptureSettings();ApplySettings(null);Check(burstGuard&&!saveReview&&injuryOn&&packOn&&rushOn);Check(stockAssist&&firmStock&&Gain("shotgun")==100 && weapon=="auto");
            Check(handMode=="auto"&&!strictShots&&!rawHandling&&dynamicBlast&&Gain("rear")==45&&Gain("retrigger")==100);
            ApplySettings(state1);Check(!rushOn&&!injuryOn&&!packOn&&!burstGuard&&saveReview&&CaptureSettings()==state1&&weapon=="shotgun"&&Gain("shotgun")==145);
            try{ApplySettings(state1.Replace("strength=25","strength=900"));Check(false);}catch(InvalidDataException){}
            try{ApplySettings(state1.Replace("handMode=L","handMode=X"));Check(false);}catch(InvalidDataException){}
            Check(CaptureSettings()==state1);
        }
    }
    static int Smoke(){
        Application.EnableVisualStyles();
        using(var f=new Dashboard(true)){
            f.CreateControl();f.UpdateView();
            f.CapturePages();
            f.TestControls();Console.WriteLine("PASS dashboard, gain defaults, profile round trip and validation");
        }
        return 0;
    }
}
