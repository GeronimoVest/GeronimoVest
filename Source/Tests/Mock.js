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
 console.log(req.url);
 const hash=crypto.createHash('sha1').update(req.headers['sec-websocket-key']+'258EAFA5-E914-47DA-95CA-C5AB0DC85B11').digest('base64');
 socket.write('HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: '+hash+'\r\n\r\n');
 function send(s){udp.send(Buffer.from('GRV1 '+s),49331,'127.0.0.1')}
 const status=Buffer.from(JSON.stringify({ConnectedPositions:['Vest']}));
 socket.write(Buffer.concat([Buffer.from([129,status.length]),status]));
 setTimeout(()=>send('READY'),1150);
 setTimeout(()=>send('END'),1300);
 setTimeout(()=>send('READY'),1410);
 setTimeout(()=>send('LIVE'),process.env.LATE?2900:1450);
 setTimeout(()=>send('LIVE'),3100);
 setTimeout(()=>send('L 1.00 80 100'),3350);
 setTimeout(()=>send('R 0.64 100 0'),3550);
 setTimeout(()=>send('U 1.00 0 0'),3750);
 setTimeout(()=>send('R NaN 0 0'),3950);
  if(process.env.V140){
  for(const [n,what] of [[3200,'TEST grip'],[4030,'GRV1 GRIP L DOWN'],[4300,'GRV1 GRIP L HOLD'],[4540,'GRV1 GRIP L UP'],[4800,'TEST direct shotgun'],[5100,'TEST direct drag'],[5410,'TEST direct struggle'],[5720,'TEST direct pickup']])setTimeout(()=>udp.send(Buffer.from(what),49331,'127.0.0.1'),n);
 }else for(const [n,what] of [[3200,"full"],[4060,'blast'],[4590,'stock'],[4870,'shot'],[5210,'kick'],[5530,'hit']])setTimeout(()=>udp.send(Buffer.from('TEST '+what),49331,'127.0.0.1'),n);
 socket.on('data',buf=>{
  buffer=Buffer.concat([buffer,buf]);
  while(buffer.length>=6){
   let n=buffer[1]&127,h=2;
   if(n===126){n=buffer.readUInt16BE(2);h=4;}
   if(buffer.length<h+4+n)return;
   let body=buffer.subarray(h+4,h+4+n);
   for(let i=0;i<n;i++)body[i]^=buffer[h+i%4];
   if((buffer[0]&15)===1)frames.push(JSON.parse(body.toString()));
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
 f.DotPoints.filter(d=>d.intensity>0).map(d=>d.index).join(',')!=='0,1,4,5')finish('Beat quadrant or timing error');
 });
});
console.log('PASS: three connection beats, one ready beat, upper left front and back');
const extra=frames.splice(3);
if(process.env.V140){
 const timings=extra.map(x=>x.Submit[0].Frame.DurationMillis);
 if(timings.join()!=[105,48,70,85,85,95,95,78,45,78,48].join())finish('Unexpected interactions '+timings);
 if(extra[3].Submit[0].Frame.DotPoints[0].intensity!==31||extra[4].Submit[1].Frame.DotPoints[0].intensity!==31)finish('Shotgun boost');
 console.log('PASS grip, hold, release, shotgun spread, drag, struggle, pickup');finish();
}
if(extra.length!==11)finish("Wrong pattern count "+extra.length);
const lit=(n,p)=>extra[n].Submit[p].Frame.DotPoints.filter(d=>d.intensity>0).map(d=>d.index).join(',');
for(let i=0;i<5;i++){
 for(let j=0;j<2;j++)if(extra[i].Submit[j].Frame.DotPoints.filter(d=>d.intensity===25).map(d=>d.index).join(',')!==[0,1,2,3].map(x=>x+4*(4-i)).join(','))finish("Blast direction");
}
if(lit(5,0)!=='2,3,6,7'||lit(5,1)!=='')finish('stock');
if(lit(7,0)!=='8,9,10,11,12,13,14,15'||lit(7,1)!=='')finish('kick');
if(!extra[6].Submit[0].Frame.DotPoints[3].intensity||extra[6].Submit[0].Frame.DotPoints[0].intensity)finish('recoil');
if(lit(8,0)!==""||lit(8,1)!=="12,13,14,15,16,17,18,19")finish("kick echo");extra.splice(8,1);if(lit(8,0)!=='9,10,13,14'||lit(8,1)!==''||lit(9,0)!=='9,10,13,14'||lit(9,1)!=='9,10,13,14')finish('hit region');
if(extra[8].Submit[0].Frame.DurationMillis!==55||extra[9].Submit[0].Frame.DurationMillis!==75||extra[9].Submit[1].Frame.DurationMillis!==110||extra[9].Submit[1].Frame.DotPoints[9].intensity!==21)finish('hit timing');
console.log('PASS rising blast, stock, kick, shoulder recoil, local hit and delayed echo');
const result=frames.map(x=>x.Submit.map(p=>[p.Frame.Position,p.Frame.DurationMillis,p.Frame.DotPoints[0].intensity,p.Frame.DotPoints[3].intensity]));
console.log(result);
const expected=[[['VestFront',80,25,0],['VestBack',80,18,0]],[['VestFront',100,0,20],['VestBack',100,0,14]],[['VestFront',65,18,18],['VestBack',65,12,12]]];
finish(JSON.stringify(result)===JSON.stringify(expected)?null:'Unexpected frames')},6100);
});
server.listen(50883,'127.0.0.1',()=>{
 child=cp.spawn(process.argv[2],['--mock'],{windowsHide:true});
 child.stdout.on('data',d=>process.stdout.write(d));child.stderr.pipe(process.stderr);
 setTimeout(()=>finish('Timeout'),8500);
});











