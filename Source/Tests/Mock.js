const http=require('http'), crypto=require('crypto'), udp=require('dgram').createSocket('udp4'), cp=require('child_process');
let server=http.createServer(),child,frames=[],buffer=Buffer.alloc(0);
let done=false;
function finish(error){
 if(done)return; done=true;
 if(child) child.kill();
 if(error)console.error(error);
 process.exit(error?1:0);
}
server.on('upgrade',(req,socket)=>{
 console.log(req.url); if(!req.url.includes("app_id=local.tavr.vest&app_name=TAVR%20Vest"))finish("incorrect app identity");
 const hash=crypto.createHash('sha1').update(req.headers['sec-websocket-key']+'258EAFA5-E914-47DA-95CA-C5AB0DC85B11').digest('base64');
 socket.write('HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: '+hash+'\r\n\r\n');
 function send(s){udp.send(Buffer.from('TVR1 '+s),49331,'127.0.0.1')}
 const status=Buffer.from(JSON.stringify({ConnectedPositions:['Vest']}));
 // Keep the first frame separate from the HTTP upgrade for the .NET Framework client.
 setTimeout(()=>socket.write(Buffer.concat([Buffer.from([129,status.length]),status])),60);
 if(process.env.STARTUP){
   setTimeout(()=>{if(frames.length!==2)finish("Need two shoulder taps before game launch");send('READY')},1250);
   setTimeout(()=>{if(frames.length!==2)finish("Unverified heartbeat");udp.send(Buffer.from("TEST verified"),49331,"127.0.0.1")},1550);
   setTimeout(()=>{if(frames.length!==5)finish("Expected exactly three before LIVE");send("LIVE")},3270);
   setTimeout(()=>send("LIVE"),3510);
 }else{
 setTimeout(()=>send('READY'),1150);
 setTimeout(()=>send('END'),1300);
 setTimeout(()=>send('READY'),1410);
 setTimeout(()=>send('LIVE'),process.env.LATE?2900:1450);
 setTimeout(()=>send('LIVE'),3100);}
 const burst=process.env.V150,measure=process.env.PERF,stamps=[],received=[];
 if(measure){
   for(let i=0;i<60;i++)setTimeout(()=>{stamps.push(performance.now());udp.send(Buffer.from("TEST direct rifle"),49331,"127.0.0.1")},3250+100*i);
 }
 const test=(n,s)=>setTimeout(()=>udp.send(Buffer.from(s),49331,'127.0.0.1'),n);
 if(process.env.SEVERE){test(3400,'TEST severe');test(3510,'TEST severe');}else if(process.env.STARTUP){}else if(process.env.TAVGESTURES){
   for(const [n,x] of [[3250,"TVR1 STEADY L"],[3400,"TEST grip"],[3500,"TVR1 STEADY L"],
    [3820,"TVR1 BELT R"],[4130,"TVR1 SLIDE L"],[4620,"TVR1 GRIP R DOWN"],
    [4930,"TVR1 STEADY R"],[5270,"TVR1 BELT L"],[5280,"TVR1 GRIP L DOWN"],[5420,"TVR1 GRIP L HOLD"],[5590,"TVR1 GRIP L UP"],[5530,"TVR1 SLIDE U"],
    [5710,"TVR1 BELT Q"],[5850,"TVR1 STEADY L EXTRA"]])test(n,x);
 }else if(process.env.RUSH155){
   test(3300,'TEST rush');test(3520,'TEST rush');
 }else if(process.env.PACK155){
   for(const [n,x] of [[3280,'TVR1 PACK L DRAW'],[3650,'TVR1 PACK R STOW'],[4020,'TEST injury'],[4500,'TVR1 PACK U DRAW'],[4740,'TVR1 PACK R DRAW'],[5200,'TVR1 PACK L STOW']])test(n,x);
 }else if(process.env.HAND155){
   for(const [n,s] of [[3270,"TVR1 GRIP L DOWN"],[3290,"TVR1 GRIP R DOWN"],
    [3310,"TVR1 TRIGGER L DOWN"],[3420,"TVR1 TRIGGER L UP"],[3590,"TEST shot"],
    [3720,"TVR1 TRIGGER R DOWN"],[3840,"TVR1 TRIGGER R UP"],[3990,"TEST shot"],
    [4060,"TVR1 GRIP L HOLD"],[4080,"TVR1 GRIP R HOLD"],[4150,"TVR1 TRIGGER L DOWN"],
    [4190,"TEST direct pistol"],[4250,"TVR1 TRIGGER L UP"],[4440,"TVR1 TRIGGER R DOWN"],
    [4490,"TEST direct pistol"],[4530,"TVR1 TRIGGER R UP"],[4680,"TVR1 TRIGGER L DOWN"],
    [4800,"TVR1 TRIGGER L UP"]])test(n,s);
 }else if(process.env.V154){
 for(const [n,s] of [[3300,"direct rifle"],[3560,"direct rifle"],[4020,"blast"],[4600,"direct hotblast"],[5100,"direct kick"],[5150,"direct stock"]])test(n,"TEST "+s);
 }else if(process.env.V153){
   for(const [n,s] of [[3300,"holster"],[3500,"holster"],[3900,"whiz"],[4400,"hotblast"]])test(n,"TEST direct "+s);
 }else if(process.env.GEAR){
   for(const [n,s] of [[3300,"TVR1 TRIGGER L DOWN"],[3350,"TEST direct pistol"],[3500,"TVR1 GRIP R DOWN"],[3540,"TEST direct rifle"],[3700,"TVR1 GRIP R UP"],[3710,"TVR1 TRIGGER L HOLD"],[3750,"TEST direct rifle"],[3980,"TEST direct reload"],[4380,"TEST direct slide"],[4700,"TEST direct bump"],[5000,"TEST direct hit"],[5520,"TEST direct nvg"]])test(n,s);
 }else if(process.env.REJOIN){
   function report(present){
     const data=Buffer.from(JSON.stringify({ConnectedPositions:present?['Vest']:[]}));
     socket.write(Buffer.concat([Buffer.from([129,data.length]),data]));
   }
   setTimeout(()=>report(false),3300);
   test(3460,'TEST direct pistol');
   setTimeout(()=>report(true),3550);
   test(3640,'TEST direct rifle');
 }else if(measure){}else if(burst){
   for(const [n,s] of [[3200,'TEST strict'],[3220,'TEST shot'],[3250,'TVR1 TRIGGER L DOWN'],
    [3280,'TVR1 TRIGGER L UP'],[3500,'TVR1 TRIGGER L DOWN'],[3505,'TVR1 U 1 60 150'],
    [3520,'TEST direct pistol'],[3610,'TEST shot'],[3620,'TVR1 TRIGGER L UP'],
    [3800,'TVR1 TRIGGER R DOWN'],[3820,'TEST direct rifle'],[3850,'TEST shot'],[3920,'TVR1 TRIGGER R UP'],
    [4150,'TEST blast'],[4250,'TVR1 TRIGGER R DOWN'],[4270,'TEST shot'],[4350,'TVR1 TRIGGER R UP'],
    [4800,'TEST grip'],[4850,'TVR1 GRIP L DOWN'],[5120,'TVR1 GRIP L HOLD'],[5400,'TVR1 GRIP L UP'],
    [5630,'TEST direct drag']])test(n,s);
 }else{
   test(3200,'TEST full');
   for(const [n,s] of [[3350,'L 1.00 80 100'],[3550,'R 0.64 100 0'],[3750,'U 1.00 0 0'],[3950,'R NaN 0 0']])test(n,'TVR1 '+s);
   for(const [n,s] of [[4060,'blast'],[4590,'stock'],[4870,'shot'],[5210,'kick'],[5530,'hit']])test(n,'TEST '+s);
 }
 socket.on('data',buf=>{
  buffer=Buffer.concat([buffer,buf]);
  while(buffer.length>=6){
   let n=buffer[1]&127,h=2;
   if(n===126){n=buffer.readUInt16BE(2);h=4;}
   if(buffer.length<h+4+n)return;
   let body=buffer.subarray(h+4,h+4+n);
   for(let i=0;i<n;i++)body[i]^=buffer[h+i%4];
   if((buffer[0]&15)===1){frames.push(JSON.parse(body.toString()));if(measure&&frames.length>6)received.push(performance.now());}
   buffer=buffer.subarray(h+4+n);
  }
 });
 setTimeout(()=>{const shoulders=frames.splice(0,2);
if(shoulders.length!==2 || shoulders.some((x,i)=>x.Submit.some(p=>p.Frame.DurationMillis!==175 || p.Frame.DotPoints[3*i].intensity===0 || p.Frame.DotPoints[3-3*i].intensity!==0)))finish('Bad automatic confirmation');
console.log('PASS: automatic left then right');
const beats=frames.splice(0,4);
if(beats.length!==4)finish('Missing beats');
beats.forEach((x,i)=>{
 if(x.Submit.length!==2)finish('Need both panels');
 x.Submit.forEach((p,j)=>{
 const f=p.Frame;
 if(f.Position!==['VestFront','VestBack'][j] || f.DurationMillis!==(i===3?185:105) ||
 f.DotPoints.filter(d=>d.intensity>0).map(d=>d.index).join(',')!==(j===0?'0,1,4,5':''))finish('Beat quadrant or timing error');
 });
});
console.log('PASS: three connection beats, one ready beat, left chest only');
if(process.env.STARTUP){if(frames.length)finish('Duplicate connection pulse');console.log('PASS paused startup, swapped weapon sides, verified connection, delayed LIVE and duplicate suppression');finish();}
if(measure){
 if(received.length!==60)finish('Expected 60 responses, received '+received.length);
 const times=received.map((n,i)=>n-stamps[i]).sort((a,b)=>a-b);
 console.log('Mock UDP to WebSocket delivery ms, n=60, median / p95 / max',times[29],times[56],times[59]);finish();
}
if(process.env.SEVERE){if(frames.length!==5||frames.some(x=>x.Submit[1].Frame.DotPoints.some(d=>d.intensity>0)||x.Submit[0].Frame.DotPoints.some(d=>d.index%4>=2&&d.intensity>0)))finish('Severe side or duplicate');const peaks=frames.map(x=>Math.max(...x.Submit[0].Frame.DotPoints.map(d=>d.intensity)));if(peaks[0]!==22||peaks[2]!==0||peaks[3]<10)finish('Severe peaks '+peaks);console.log('PASS severe double beat, gap, left chest, duplicate suppression');finish();}
const val=(x,i,p=0)=>x.Submit[p].Frame.DotPoints[i].intensity;
const duration=x=>x.Submit[0].Frame.DurationMillis;
const lit=(x,p)=>x.Submit[p].Frame.DotPoints.filter(d=>d.intensity>0).map(d=>d.index).join(',');
if(frames.some(x=>x.Submit.some(p=>p.Frame.DotPoints.some(d=>d.intensity>85))))finish('unsafe level');
console.log(frames.map(duration));
if(process.env.TAVGESTURES){
 if(frames.map(duration).join()!=="48,40,35,48,35,48,40,70")finish("TAV gesture timing, opt-in or invalid side");
 if(lit(frames[0],0)!=="0,4,5"||lit(frames[0],1)||lit(frames[5],0)!=="2,6,7"||lit(frames[5],1))finish("chest mapping");
 if(lit(frames[1],0)!=="14,15,18,19"||lit(frames[1],1)||lit(frames[6],0)!=="12,13,16,17"||lit(frames[6],1))finish("belt mapping");
 if(lit(frames[7],0)!=="12,13,16,17"||lit(frames[7],1))finish("low release");
 if(lit(frames[2],0)!=="4,5"||lit(frames[3],0)!=="0,1")finish("slide movement");
 if(lit(frames[4],1)!=="6,7,10"||val(frames[4],6,1)<=val(frames[4],6))finish("pull back emphasis");
 console.log("PASS TAV grip gate, malformed rejection, steady chest, belt mirroring, slide and rear pull");finish();
}
if(process.env.RUSH155){
 if(frames.map(duration).join()!=="65,55,65,55,80,155,65,55,65,55,80,265,65,55,65,55,80")finish("rush timing");
 if(val(frames[0],1)<=val(frames[6],1)||val(frames[6],1)<=val(frames[12],1)||!val(frames[16],8))finish("rush fade");
 console.log("PASS three radiating near-miss beats and repeat suppression");finish();
}
if(process.env.PACK155){
 if(frames.length!==21)finish('pack count');
 for(let [start,edge,draw] of [[0,0,true],[4,3,false],[13,3,true],[17,0,false]]){
  for(let k=0;k<4;k++)if(!val(frames[start+k],edge+4*(draw?3-k:k),1)||duration(frames[start+k])!==56)finish('backpack direction');
 }
 if(frames.slice(8,13).map(duration).join()!=="65,55,65,55,80"||lit(frames[10],0)||val(frames[8],1)<=val(frames[8],0)||!val(frames[12],8))finish('heartbeat');
 console.log('PASS mirrored draw and stow and radiating heartbeat');finish();
}
if(process.env.HAND155){
 if(frames.map(duration).join()!=="70,70,45,45")finish("unexpected shot count, dry pull or duration");
 frames.forEach((x,i)=>{
   let primary=i%2?3:0, support=primary^3;
   for(let panel of [0,1]){
    if(val(x,primary,panel)<=val(x,support,panel)||!val(x,support,panel)||val(x,support+4,panel))finish("primary strength or echo footprint");
    for(let k=0;k<20;k++)if(val(x,k,panel)!==val(frames[i^1],k^3,panel))finish("recoil symmetry");
   }
 });
 console.log("PASS dual grip late audio rifle, direct pistol, left/right mirrors, no dry recoil");finish();
}
if(process.env.V154){
 if(val(frames[2],8)!==11||val(frames[8],8)!==38)finish("guard or direct blast");
 if(!frames.slice(14).some(x=>val(x,0)>0&&val(x,9)>0)||!frames.slice(14).some(x=>val(x,12,1)>0))finish("kick overlap");
 console.log("PASS guarded audio blast, full direct blast, stock during kick and rear follow-through");finish();
}
if(process.env.V153){
 if(frames.map(duration).join()!=="78,52,36,32,45,90,70,50,50,50")finish("153 durations");
 if(val(frames[0],5)!==28||lit(frames[0],1)||val(frames[1],5)!==12)finish("holster panel");
 if(lit(frames[2],0)!=="0"||lit(frames[3],1)!=="1"||val(frames[4],8)!==38)finish("flyby / blast");
 console.log("PASS front holster, debounce, L flyby and close blast");finish();
}
if(process.env.GEAR){
 if(frames.map(duration).join()!=="45,70,70,48,65,35,48,55,40,55,75,35")finish("equipment stages");
 if(val(frames[0],3)||val(frames[1],3)!==9||val(frames[1],0)!==25||val(frames[2],3))finish("support grip");
 if(!val(frames[3],8)||!val(frames[5],4)||!val(frames[8],0,1)||val(frames[9],0)!==35)finish("gear zones");
 console.log("PASS one-hand, support, release, reload, slide, bump, 140% hit and disabled NVG");finish();
}
if(process.env.REJOIN){
 if(frames.length!==1||duration(frames[0])!==70||!val(frames[0],0))finish('Rejoin lost the fresh shot or replayed stale feedback');
 console.log('PASS reconnect, dropped offline pistol, immediate rifle and no repeated shoulders');finish();
}
if(burst){
 const solo=(x,left)=>x.Submit.every(p=>p.Frame.DotPoints.every(d=>!d.intensity || ((d.index%4<2)===left)));
 if(duration(frames[0])!==45 || !solo(frames[0],true) || duration(frames[1])!==70 || !solo(frames[1],false))finish('trigger side or duration');
 if(lit(frames[2],0).split(',').length!==20)finish('duplicate recoil');if(!frames.slice(2).some(x=>val(x,3)>=24 && val(x,3)>val(x,0) && x.Submit[0].Frame.DotPoints.slice(4).some(d=>d.index%4<2 && d.intensity)))finish('missing concurrent blast and right recoil');
 if(frames.slice(-5).map(duration).join()!=='35,48,70,95,95')finish('grip or drag');
 console.log('PASS strict audio, dry pull, paired shots, hand swap, concurrent blast and recoil, grip and drag');finish();
}
const raw=frames.splice(0,3);
if(!raw[0]||val(raw[0],0)!==25||val(raw[0],3)||val(raw[1],3)!==20||val(raw[1],0)||val(raw[2],0)!==18||val(raw[2],3)!==18)finish('raw mapping');
const rest=frames.slice(-7);
if(lit(rest[0],0)!=='2,3,6,7'||lit(rest[0],1)!=='')finish('stock');
if(!val(rest[1],3)||val(rest[1],0))finish('rifle');
if(lit(rest[2],0)!=='8,9,10,11,12,13,14,15'||lit(rest[3],1)!=='12,13,14,15,16,17,18,19')finish('kick');
if(lit(rest[4],0)!=='9,10,13,14'||lit(rest[4],1)!==''||lit(rest[5],1)!=='9,10,13,14')finish('hit echo');
if(lit(rest[6],0)!==''||lit(rest[6],1)!=='9,10,13,14')finish('rear tail');if(frames.length<13)finish('missing blast stages');
console.log('PASS raw handling, blast, stock, rifle, kick, hit and echo');finish();
},measure?9600:6200);
});
server.listen(50883,'127.0.0.1',()=>{
 child=cp.spawn(process.argv[2],process.env.STARTUP?['--mock','--startup']:['--mock'],{windowsHide:true});
 child.stdout.on('data',d=>process.stdout.write(d));child.stderr.pipe(process.stderr);
 setTimeout(()=>finish('Timeout'),11500);
});



