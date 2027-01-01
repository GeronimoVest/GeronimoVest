const {spawnSync}=require('child_process');
const path=require('path');
const exe=path.resolve(__dirname,'../Built/TAVR Vest.exe');
const scenarios=['STARTUP','SEVERE','BASE','TAVGESTURES','REJOIN','HAND155','PACK155','RUSH155','GEAR','V153','V154','V150','PERF'];
const env={...process.env};
for(const mode of [...scenarios,'LATE'])delete env[mode];
let ok=0;
const requested=process.argv.slice(2);
const run=requested.length?requested:scenarios;
for(const mode of run){
 if(!scenarios.includes(mode))throw new Error('Unknown test '+mode);
 console.log('Testing '+mode);
 const res=spawnSync(process.execPath,[path.resolve(__dirname,'Mock.js'),exe],{env:{...env,[mode]:'1'},windowsHide:true,stdio:'inherit',timeout:15000});
 if(res.status===0)ok++;else console.error('FAIL '+mode);
}
console.log('Passed '+ok+' of '+run.length+' scenarios');
if(ok!==run.length)process.exitCode=1;

