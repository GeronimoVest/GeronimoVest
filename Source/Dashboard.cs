using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Collections.Generic;
partial class Bridge {
    sealed class Dashboard : Form {
        static readonly Color ink=Color.FromArgb(15,23,31),card=Color.FromArgb(25,37,49),soft=Color.FromArgb(41,57,72),accent=Color.FromArgb(107,231,193),muted=Color.FromArgb(180,198,211),amber=Color.FromArgb(255,199,128);
        readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
        readonly List<Panel> pages=new List<Panel>();
        readonly List<Button> nav=new List<Button>(),previews=new List<Button>();
        readonly List<Meter> meters=new List<Meter>();
        readonly bool testing;
        Label status,percent,stats,state,help,audioInfo,directInfo,profileNote,saveState;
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
            var b=Btn(this,"   "+title,18,111+i*50,169,()=>Switch(i),false,42);
            b.TextAlign=ContentAlignment.MiddleLeft;b.Font=Face(15,true);nav.Add(b);
            var p=Box(this,205,99,711,441,card);pages.Add(p);
            Line(p,title,22,13,660,33,22,Color.White,true);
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
            readonly string key;
            readonly Label label;
            public Meter(string id,Label value){
                key=id;label=value;DoubleBuffered=true;TabStop=true;Cursor=Cursors.Hand;
                AccessibleName=id+" percentage";AccessibleRole=AccessibleRole.Slider;
            }
            public void Sync(){
                string s=Gain(key)+"%";if(label.Text==s)return;
                label.Text=s;AccessibleDescription=s;Invalidate();
            }
            protected override void OnPaint(PaintEventArgs e){
                int min=MinimumGain(key),w=Width-20;
                int x=10+(Gain(key)-min)*w/(150-min);
                var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using(var dim=new SolidBrush(soft))using(var on=new SolidBrush(accent)){
                    g.FillRectangle(dim,10,16,w,5);g.FillRectangle(on,10,16,x-10,5);
                    g.FillRectangle(Brushes.White,10+(100-min)*w/(150-min),13,1,11);
                    g.FillEllipse(on,x-7,11,14,14);
                }
                if(Focused)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Color.White,card);
            }
            protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
            protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
            void MoveTo(int x){
                int min=MinimumGain(key);
                SetGain(key,min+5*(int)Math.Round((x-10)*(150-min)/(5.0*(Width-20))));Sync();
            }
            protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Capture=true;Focus();MoveTo(e.X);}}
            protected override void OnMouseMove(MouseEventArgs e){if(Capture&&e.Button==MouseButtons.Left)MoveTo(e.X);}
            protected override void OnMouseUp(MouseEventArgs e){Capture=false;}
            protected override bool IsInputKey(Keys keyData){return keyData==Keys.Left||keyData==Keys.Right||base.IsInputKey(keyData);}
            protected override void OnKeyDown(KeyEventArgs e){
                if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right){SetGain(key,Gain(key)+(e.KeyCode==Keys.Left?-5:5));Sync();e.Handled=true;}
            }
        }
        void Row(Control p,int y,string caption,string key,string preview){
            Line(p,caption,23,y,177,37,15,Color.White,true);
            var label=Line(p,"",514,y,62,37,15,accent,true);label.TextAlign=ContentAlignment.MiddleCenter;
            var m=new Meter(key,label){Bounds=new Rectangle(199,y,311,37)};p.Controls.Add(m);meters.Add(m);m.Sync();
            if(preview!=null)previews.Add(Btn(p,"Test",594,y+2,94,()=>{if(!testing&&detected&&!paused)Preview(preview);},false,33));
        }
        ComboBox Combo(Control p,int x,int y,int w,bool editable){
            var cb=new ComboBox{Bounds=new Rectangle(x,y,w,36),Font=Face(17),DropDownStyle=editable?ComboBoxStyle.DropDown:ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(226,236,240),ForeColor=ink,MaxLength=40};
            p.Controls.Add(cb);return cb;
        }
        void Launch(){
            if(testing||game||ready||Now<launchAfter)return;
            try{
                using(var request=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("steam://rungameid/2019620"){UseShellExecute=true})){}
                launchAfter=Now+20000;
            }catch(Exception ex){MessageBox.Show(this,ex.Message+" Open Geronimo from SteamVR instead.","Steam launch");}
        }
        public Dashboard(bool test=false){
            testing=test||mock;
            if(!testing)LoadStartupSettings();
            saved=CaptureSettings();
            Text="Geronimo  /  Vest Bridge  1.4.0";BackColor=ink;ForeColor=Color.White;DoubleBuffered=true;
            AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(938,654);
            FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
            Line(this,"GERONIMO",24,16,177,36,26,Color.White,true);
            Line(this,"VEST BRIDGE   /   1.4.0",26,50,174,22,12,accent,true);
            status=Line(this,"",226,17,291,30,18,Color.White,true);
            saveState=Line(this,"",227,49,297,22,13,muted);
            Line(this,"MASTER",538,28,70,32,12,muted,true);
            minus=Btn(this,"− 5",610,24,58,()=>strength=Math.Max(10,strength-5));
            percent=Line(this,"",669,24,74,39,19,accent,true);percent.TextAlign=ContentAlignment.MiddleCenter;
            plus=Btn(this,"+ 5",744,24,58,()=>strength=Math.Min(85,strength+5));
            pause=Btn(this,"",812,24,104,()=>paused=!paused);
            Box(this,22,84,894,1,soft);
            var p=Page("Connection","Connect one vest in bHaptics Player. Keep the bridge open while playing.");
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
            Line(p,"Startup check     Left tap, right tap, then three OpenXR beats and one VR ready beat.",23,393,665,28,14,muted);
            p=Page("Weapons","Auto falls back to Rifle without weapon data. Raise rapid response for faster pulses.");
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
            string[] labels={"Pistol","SMG","Rifle","Shotgun boost","Precision","Suppressed","Stock tap","Rapid response"};
            for(int i=0;i<8;i++){string k=i<6?weaponKeys[i+1]:i==6?"stock":"rapid";Row(p,121+39*i,labels[i],k,i==7?null:k);}
            p=Page("Damage","Incoming hits use adapter data when available. Test pulses do not confirm game detection.");
            Row(p,86,"Incoming damage","hit","hit");Row(p,133,"Opposite panel","echo","hit");Row(p,180,"Bullet whiz","whiz","whiz");
            direction=Btn(p,"",23,239,212,()=>directional=!directional);
            echo=Btn(p,"",249,239,210,()=>echoOn=!echoOn);
            flash=Btn(p,"",472,239,216,()=>flashOn=!flashOn);
            Line(p,"Flash assist estimates hits from a red flash and game audio. Keep the game mirror visible in the foreground. No images are saved.",23,293,655,58,15,muted);
            Line(p,"Direction depends on the game adapter. A sound alone cannot locate a wound.",23,357,650,53,15,muted);
            p=Page("Interactions","Adjust each effect relative to its normal strength. Set a level to zero to mute that cue.");
            Row(p,83,"Door kick","kick","kick");Row(p,130,"Grab","grab","grab");Row(p,177,"Handling","handling","handling");
            Row(p,224,"Optic click","optic","optic");Row(p,271,"Target","aim","aim");
            Row(p,318,"Pickup","pickup","pickup");handling=Btn(p,"",23,360,209,()=>light=!light);
            grip=Btn(p,"",246,360,210,()=>gripAssist=!gripAssist);grip.AccessibleDescription="Estimates grip from OpenXR squeeze input. Unrelated objects can trigger a response.";Line(p,"Light limits rumble. Grip assist estimates squeezes and can trigger on unrelated objects.",23,402,660,30,14,muted);
            p=Page("Explosions","The blast pattern rises from waist to shoulders across both vest panels.");
            Row(p,83,"Full blast","blast","blast");Row(p,130,"Nearby blast","near","near");Row(p,177,"Decay","decay",null);Row(p,224,"Blast threshold","threshold",null);
            Line(p,"Sensitivity",23,277,200,35,16,accent,true);
            Line(p,"Lower the audio threshold for quieter blasts. Raise it to reduce false triggers.",23,313,650,26,15,muted);
            Line(p,"Nearby blast",23,352,200,30,16,accent,true);
            Line(p,"The optional game adapter can report nearby effects without confirmed damage.",23,384,660,30,15,muted);


            p=Page("Diagnostics","Newest first. A sent frame confirms submission to Player, not physical feedback.");
            Line(p,"TIME                         SOURCE                    EVENT                    RESULT  /  DELAY",24,83,660,28,13,accent,true);
            history=new ListBox{Bounds=new Rectangle(23,119,665,299),IntegralHeight=false,BackColor=ink,ForeColor=Color.White,BorderStyle=BorderStyle.None,Font=new Font("Consolas",14,GraphicsUnit.Pixel),HorizontalScrollbar=true};p.Controls.Add(history);
            p=Page("Profiles","Changes are saved automatically. Named profiles keep separate copies of your settings.");
            Line(p,"PROFILE NAME",23,88,400,20,13,accent,true);
            names=Combo(p,23,122,666,true);
            Btn(p,"Save snapshot",23,175,209,()=>Profile(0),true);
            Btn(p,"Load profile",249,175,209,()=>Profile(1));
            Btn(p,"Delete profile",475,175,213,()=>Profile(2));
            profileNote=Line(p,"Type a new name to save, or pick a profile from the list.",23,223,665,59,15,muted);
            Box(p,23,291,665,1,soft);
            Btn(p,"Reset to defaults",23,323,209,()=>Profile(3));
            Line(p,"Restore 25% master strength and original controls. Named snapshots remain available.",255,307,431,69,15,muted);
            Line(p,testing?@"%LOCALAPPDATA%\GeronimoVest\1.4.0":configDir,23,389,664,34,13,muted);
            Line(this,"Test sends a real pulse",26,449,172,24,13,amber,true);Line(this,"LEVELS",26,477,164,21,12,accent,true);
            Line(this,"100% = normal\n150% = 1.5× normal",26,497,170,47,14,muted);
            stats=Line(this,"",24,548,887,36,14,muted);
            exit=Btn(this,"Close bridge",20,590,167,Close);
            launch=Btn(this,"Start Geronimo",205,590,711,Launch,true);
            Switch(0);UpdateView();timer.Interval=150;timer.Tick+=(s,e)=>UpdateView();timer.Start();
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
            var data=CaptureSettings();
            if(data==saved){dirtyAt=-1;return;}
            if(dirtyAt<0)dirtyAt=Now;
            if(!closing&&Now-dirtyAt<350)return;
            try{WriteConfig(configFile,data);saved=data;dirtyAt=-1;settingsError="";}
            catch(Exception e){settingsError="Save failed. "+e.Message;dirtyAt=Now+3000;}
        }
        public void UpdateView(){
            Persist(false);
            status.Text=failure!=null?"Bridge stopped":paused?"Feedback paused":player;
            saveState.Text=settingsError!=""?settingsError:dirtyAt>=0?"Saving changes…":"Current settings saved locally";
            saveState.ForeColor=settingsError!=""?amber:muted;
            values[0].Text=detected||player=="Pair a vest"||player=="Player connected"?"Connected":player;
            values[1].Text=detected?"Connected":"Waiting";
            values[2].Text=live?"VR ready":ready?"Connected":"Waiting";
            values[3].Text=game?"Running":"Waiting";
            state.Text=failure!=null?"Bridge stopped":paused?"Feedback paused":game&&!ready?"Game detected":notice;
            help.Text=failure??(!detected?"Connect your vest in bHaptics Player. Keep this window open.":paused?"Click Resume to continue.":live?"VR session started. Keep the bridge running during play.":ready?"Waiting for the VR session. Keep your headset awake.":game?"If this persists, restart Geronimo with this bridge open.":"Click Start Geronimo or launch from SteamVR.");
            percent.Text=strength+"%";swap.Text=flip?"Restore sides":"Swap sides";pause.Text=paused?"Resume":"Pause";
            bool input=Now-Interlocked.Read(ref signalAt)<1200;
            audioInfo.Text=enabled?"Audio ON   /   "+(!game?"Waiting for game":paused?"Paused":!detected?"Waiting for vest":input?"Signal detected":sound=="Connected"?"No recent sound":sound)+"     /     Cues  "+Interlocked.Read(ref heard):"Audio OFF   /   Controller and optional game events only";
            directInfo.Text="Direct events   /   "+(Adapter?"Receiving":"Adapter inactive")+"     /     Events  "+Interlocked.Read(ref directCount);
            flash.Text=flashOn?"Flash assist: On":"Flash assist: Off";
            handling.Text=light?"Handling: Light":"Handling: Full";grip.Text=gripAssist?"Grip assist: On":"Grip assist: Off";
            direction.Text=directional?"Direction: On":"Direction: Off";
            echo.Text=echoOn?"Hit echo: On":"Hit echo: Off";int index=Array.IndexOf(weaponKeys,weapon);weapons.Text="Weapon: "+weaponLabels[index]+"   ▼";foreach(ToolStripMenuItem item in weaponMenu.Items)item.Checked=item.Text==weaponLabels[index];shots.Text=through?"Gunfire: Through":"Gunfire: Shoulder";
            launch.Enabled=!game&&!ready&&Now>=launchAfter;
            launch.Text=game||ready?"Geronimo running":Now<launchAfter?"Opening Steam...":"Start Geronimo";
            sounds.Text=enabled?"Turn audio cues off":"Turn audio cues on";side.Text="Stock side: "+(stockLeft?"Left":"Right");
            stats.Text=String.Format("Rumble  {0}      Pulses sent  {1}      Last  /  {2}",Interlocked.Read(ref events),Interlocked.Read(ref sends),activity);
            foreach(var m in meters)m.Sync();
            foreach(var b in previews){b.Enabled=detected&&!paused;b.BackColor=b.Enabled?soft:muted;}
            if(selected==5){
                var rows=History()??new string[0];string top=rows.Length>0?rows[0]:"Waiting for the first event";
                if(lastHistory!=top){lastHistory=top;history.BeginUpdate();history.Items.Clear();if(rows.Length>0)history.Items.AddRange(rows);else history.Items.Add(top);history.EndUpdate();}
            }
        }
        protected override void Dispose(bool disposing){if(disposing){timer.Dispose();weaponMenu.Dispose();Persist(true);}base.Dispose(disposing);}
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
                if(child is Panel && pages.Contains((Panel)child) && child!=pages[active])continue;
                var bounds=child.Bounds;bounds.Offset(offset);child.CreateControl();child.DrawToBitmap(img,bounds);
                if(child is Panel)CaptureChildren(child,img,bounds.Location,active);
            }
        }
        internal void TestControls(){
            var method=typeof(Button).GetMethod("OnClick",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            foreach(var b in new[]{plus,minus,swap,sounds,side,echo,shots,flash,handling,pause,grip,direction})method.Invoke(b,new object[]{EventArgs.Empty});
            Check(strength==25 && flip && !enabled && stockLeft && !echoOn && through && flashOn && !light && paused && gripAssist && !directional);
            for(int j=0;j<pages.Count;j++){Switch(j);UpdateView();}
            ((ToolStripMenuItem)weaponMenu.Items[4]).PerformClick();SetGain("shotgun",145);
            var state1=CaptureSettings();ApplySettings(null);Check(Gain("shotgun")==125 && weapon=="auto");
            ApplySettings(state1);Check(CaptureSettings()==state1&&weapon=="shotgun"&&Gain("shotgun")==145);
            try{ApplySettings(state1.Replace("strength=25","strength=900"));Check(false);}catch(InvalidDataException){}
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




