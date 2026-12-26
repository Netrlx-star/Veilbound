import fs from 'fs'
const g={}
for(const f of fs.readdirSync('.').filter(x=>/_h\d_\d+\.log$/.test(x))){const t=fs.readFileSync(f,'utf8');const w=t.match(/^WHOLE.*$/m);if(!w){continue}
const k=f.replace(/_\d+\.log$/,'');const o=g[k]??={rows:{},c:{},n:0,s:{},err:0};o.err+=(t.match(/SCRIPT ERROR|Unhandled/g)||[]).length
const n=+w[0].match(/runs=(\d+)/)[1];o.n+=n;for(const x of ['unbeaten'])o.s[x]=(o.s[x]||0)+ +w[0].match(/unbeaten=(\d+)/)[1]
for(const x of ['deaths','gross','room','boss','rallied','heartsDropped','t1','t2','t3'])o.s[x]=(o.s[x]||0)+n*+w[0].match(new RegExp('\\|'+x+'=([\\d.]+)'))[1]
const c=t.match(/^CAUSE\|(\{.*\})\|floors=([\d./]+)/m);for(const m of c[1].matchAll(/"([^"]+)": (\d+)/g))o.c[m[1].replace("\\'","'")]=(o.c[m[1].replace("\\'","'")]||0)+ +m[2]
o.fl=(o.fl||[0,0,0]).map((v,i)=>v+n*+c[2].split('/')[i])
for(const r of t.match(/^ROWS\|(.*)$/m)[1].trim().split(',')){const a=r.split(':').map(Number);o.rows[a[0]]=a}}
const cs=["a Shooter's tear","a Stone Eye's orb","a Charger's rush","a Charger","a Chaser","a Slime's leap","a Slime","a Fly"]
for(const [k,o] of Object.entries(g).sort((a,b)=>a[0].split('_h')[1].localeCompare(b[0].split('_h')[1])||a[0].localeCompare(b[0]))){
const a=x=>(o.s[x]/o.n).toFixed(1);const h=k.split('_h')[1],b=g[(k[0]=='D'?'Dbase_h':'base_h')+h];let p='';if(b){const d=Object.keys(o.rows).filter(s=>b.rows[s]).map(s=>o.rows[s][1]-b.rows[s][1]);const m=d.reduce((x,y)=>x+y,0)/d.length;const sd=Math.sqrt(d.reduce((x,y)=>x+(y-m)**2,0)/(d.length-1));p=`d=${m.toFixed(1)}+-${(1.96*sd/Math.sqrt(d.length)).toFixed(1)}(${d.length})`}
const low=Object.values(o.rows).map(r=>r[4]?0:Math.min(r[3],8)).sort((x,y)=>x-y);const le2=low.filter(x=>x<=2).length;
console.log(k.padEnd(10),`${o.s.unbeaten}/${o.n} dth ${(o.s.deaths/o.n).toFixed(2)} gross ${a('gross')} room ${a('room')} boss ${a('boss')} won ${a('rallied')} hearts ${a('heartsDropped')} fl ${o.fl.map(x=>(x/o.n).toFixed(1)).join('/')} low<=2 ${le2} t3 ${a('t3')} ${p} | ${cs.map(c=>c.replace(/^a /,'').replace(/ /g,'')+' '+((o.c[c]||0)/o.n).toFixed(1)).join(', ')}${o.err?' ERR'+o.err:''}`)}
