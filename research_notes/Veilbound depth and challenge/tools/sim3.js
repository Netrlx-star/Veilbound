const fs=require('fs');const R='C:/Users/nsarh/source/repos/CrashOut/Netrlx-star/Veilbound/scripts/';
const it=fs.readFileSync(R+'items/ItemData.cs','utf8'),ac=fs.readFileSync(R+'items/ActiveItemData.cs','utf8'),sy=fs.readFileSync(R+'items/SynergyData.cs','utf8'),ach=fs.readFileSync(R+'systems/AchievementCatalog.cs','utf8');
const parse=(t,act)=>[...t.matchAll(/Id = "([a-z_]+)",\s*Quality = ItemQuality\.(\w+), Pools = ([^,]+), Tags = ([^,\n]+),/g)].map(m=>({id:m[1],q:m[2][0],p:m[3],stat:/Stat/.test(m[4]),act}));
const items=[...parse(it,0),...parse(ac,1)];
const syn=[...sy.matchAll(/Id = "(\w+)", Name[\s\S]*?Members = new\[\] \{([^}]+)\}(?:,\s*Threshold = (\d))?/g)].map(m=>({id:m[1],m:[...m[2].matchAll(/"(\w+)"/g)].map(x=>x[1]),t:+m[3]||0}));
console.log(items.filter(i=>!i.act).length,'relics',items.filter(i=>i.act).length,'actives',syn.length,'syn');
const bal=fs.readFileSync(R+'../docs/balance.md','utf8');const nm=t=>[...t.matchAll(/Id = "([a-z_]+)",[\s\S]*?Name = "([^"]+)"/g)].map(m=>[m[1],m[2]]);
const names=new Map([...nm(it),...nm(ac)].map(([a,b])=>[b,a]));const locked=new Set();for(const l of bal.split('\n')){const c=l.split('|').map(x=>x.trim());if(names.has(c[1])&&c.length>6&&c[c.length-2]!='start')locked.add(names.get(c[1]))}
console.log('locked',locked.size);
// seeded prng
let s=12345;const rnd=()=>{s|=0;s=s+0x6D2B79F5|0;let t=Math.imul(s^s>>>15,1|s);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296};
const odds=[[.7,.25],[.5,.35],[.3,.45]];
function draw(pool,f,gone,fresh,force){const wantA=force===undefined?rnd()<.25:force;const r=rnd(),o=odds[Math.min(f,3)-1];const q=r<o[0]?'C':r<o[0]+o[1]?'U':'R';
 const ord={C:'CUR',U:'URC',R:'RUC'}[q];
 for(const p of pool=='Treasure'?[pool]:[pool,'Treasure'])for(const a of [wantA,!wantA])for(const z of ord){const c=items.filter(i=>i.q==z&&!!i.act==a&&i.p.includes(p)&&!gone.has(i.id)&&!(fresh&&locked.has(i.id)));if(c.length){const x=c[Math.floor(rnd()*c.length)];gone.add(x.id);return x}}
 return {id:'filler',stat:1,q:'C'}}
const done=(own,extra)=>syn.concat(extra||[]).filter(y=>y.m.filter(m=>own.has(m)).length>=(y.t||y.m.length));
// crude open-damage index against one boss, outside the guard
let V={};function power(own,h){if(V.pct)return power2(own,h);const O=x=>own.has(x);const blade=h.blade;let d=h.d,dl=h.dl;
 const flat={veil_tear:1.5,ghost_needle:.8,twin_prism:.5,death_scythe:1,viper_fang:.5,solar_core:.8,wraithglass_lens:.3,heavy_reliquary:1};
 for(const k in flat)if(O(k))d+=flat[k];if(O('quickening_shard'))dl-=.1;if(O('trinity_core'))dl-=.04;let shots=1;if(O('twin_prism'))shots+=1;if(O('trinity_core'))shots+=2;if(O('twin_prism')&&O('trinity_core')){shots++;dl-=.03}
 dl=Math.max(.12,dl);let hit=d;
 if(!blade){const eff=1+(O('twin_prism')?.9:0)+(shots-1-(O('twin_prism')?1:0))*.5;hit*=eff;if(O('swelling_ember'))hit*=1.25;if(O('returning_sickle'))hit*=1.6;if(O('gargoyle_pup'))hit*=1.35}
 else{if(['twin','x'].length&&['death_scythe','rubber_core','hollow_comet','splinterglass','wraithglass_lens','swelling_ember','gravebloom_seed','returning_sickle'].some(O))hit*=1.4;if(O('gargoyle_pup'))hit*=1.35}
 if(O('frost_needle')&&O('ghost_needle'))hit*=1.75;let dps=hit/dl; if(O('sermon_bell'))dps*=1.125;
 if(O('thorned_rosary'))dps+=.25/3*12/dl*(blade?1:1);
 if(O('solar_core'))dps+=d;if(O('viper_fang'))dps+=d*.533;if(O('executioners_brand'))dps*=1.11;if(O('spectral_blade'))dps+=d*.5;
 if(h.star)dps*=1.0625;if(h.rup)dps+=12/3/dl;return dps}
const H={wanderer:{d:4,dl:.36,star:1},bladesmith:{d:6.5,dl:.3,blade:1,rup:1}};
function run(o){const gone=new Set(),own=new Set();let act=null,n=0,st=0,pw=[];const h=H[o.hero];const base=power(new Set(),h);
 for(let f=1;f<=3;f++){for(const pool of ['Treasure','Shop','Secret','Boss']){
   if(pool=='Boss'){pw.push(power(own,h)/base);if(f==3)break}
   const src=pool=='Boss'?'Treasure':pool; if(!o.rooms.includes(pool))continue;
   const k=(o.k[pool]||1);let c;
   if(k>1){const a=draw(src,f,gone,o.fresh);c=[a];while(c.length<k){let b;let tr=0;do{if(b)gone.delete(b.id);b=draw(src,f,gone,o.fresh);tr++;}while(tr<40&&((o.noTwoStat&&c.some(x=>x.stat)&&b.stat)||(o.rule=='opposite'&&attack.has(a.id)==attack.has(b.id))||(o.rule=='same'&&attack.has(a.id)!=attack.has(b.id))));c.push(b)}}else c=[draw(src,f,gone,o.fresh)];
   const val=x=>{const w=new Set(own);if(x.act){if(act)w.delete(act);w.add(x.id)}else w.add(x.id);
     if(o.pick=='power')return power(w,h)+rnd()*1e-3;
     if(o.pick=='syn'){let v=done(w,o.extra).length*10;for(const y of syn.concat(o.extra||[]))if(y.m.includes(x.id))v+=y.m.filter(m=>w.has(m)).length-1;for(const y of syn)if(y.m.includes(x.id))v+=.05;return v+rnd()*.01}
     return rnd()};
   for(const x of c)x._v=val(x);c.sort((a,b)=>b._v-a._v);const x=c[0];n++;if(x.stat)st++;if(x.act){if(act)own.delete(act);act=x.id;own.add(x.id)}else own.add(x.id);
   if(!o._ever)o._ever=0;
   for(const y of done(own,o.extra))o.got.add(y.id)}}
 return{n,st,pw}}
function many(o,N=20000){let p=0,t=0,any=0,st=0,n=0,P=[[],[],[]];for(let i=0;i<N;i++){o.got=new Set();const r=run(o);const ids=[...o.got];const set=ids.some(x=>syn.find(y=>y.id==x)?.t),pair=ids.some(x=>!syn.find(y=>y.id==x)?.t);if(pair)p++;if(set)t++;if(pair||set)any++;st+=r.st;n+=r.n;r.pw.forEach((v,j)=>P[j].push(v))}
 const q=(a,f)=>{a.sort((x,y)=>x-y);return a[Math.floor(a.length*f)].toFixed(2)};
 return `n ${(n/N).toFixed(1)} stat ${(100*st/n).toFixed(0)}% pair ${(100*p/N).toFixed(0)} set ${(100*t/N).toFixed(0)} any ${(100*any/N).toFixed(0)} | power b1 ${q(P[0],.5)} b2 ${q(P[1],.5)} b3 ${q(P[2],.5)} (p10 ${q(P[2],.1)} p90 ${q(P[2],.9)})`}
const extra=JSON.parse(process.argv[2]||'[]');


function power2(own,h){const O=x=>own.has(x),blade=h.blade;let p=0;
 const pct={veil_tear:.2,ghost_needle:.12,death_scythe:.12,viper_fang:.05,solar_core:.05,wraithglass_lens:.05,heavy_reliquary:.25};
 for(const k in pct)if(O(k))p+=pct[k];const d=h.d*(1+p);let dl=h.dl*(1-(O('quickening_shard')?.15:0));if(O('heavy_reliquary'))dl*=1.1;
 let hit=d;const tw=O('twin_prism'),tr=O('trinity_core');
 if(!blade){ // shares of one shot: twin 2x65%, trinity 3x50%, both 4x45%
  if(tw&&tr)hit*=.45*(1+.9+1);else if(tw)hit*=.65*1.9;else if(tr)hit*=.5*2;
  if(O('swelling_ember'))hit*=1.25;if(O('returning_sickle'))hit*=1.6*(V.sickle||1);if(O('gargoyle_pup'))hit*=1.35}
 else{if(['death_scythe','rubber_core','hollow_comet','splinterglass','wraithglass_lens','swelling_ember','gravebloom_seed','returning_sickle'].some(O))hit*=1.4;if(O('gargoyle_pup'))hit*=1.35}
 if(O('frost_needle')&&O('ghost_needle'))hit*=V.lance||1.75;let dps=hit/dl;if(O('sermon_bell'))dps*=1.125;
 if(O('thorned_rosary'))dps+=1/dl;if(O('solar_core'))dps+=d*(V.dot||1);if(O('viper_fang'))dps+=d*.533*(V.dot||1);if(O('executioners_brand'))dps*=1.11;if(O('spectral_blade'))dps+=d*.5;
 if(h.star)dps*=1.0625;if(h.rup)dps+=4/dl;return dps}
const attack=new Set('veil_tear quickening_shard ghost_needle twin_prism trinity_core death_scythe viper_fang solar_core heavy_reliquary swelling_ember returning_sickle gargoyle_pup sermon_bell thorned_rosary executioners_brand spectral_blade'.split(' '));
const T=['Treasure','Boss'],A=['Treasure','Shop','Boss'];

for(const v of [{}, {pct:1}])for(const fresh of [0,1])for(const [rn,rooms] of [['T+B',T],['T+S+B',A]])for(const [rule,k] of [['one',{}],['noTwoStat',{Treasure:2}],['same',{Treasure:2}],['same T+B',{Treasure:2,Boss:2}]])for(const pick of rule=='one'?['rand']:['syn','power'])for(const hero of pick=='syn'?['wanderer']:['wanderer','bladesmith']){V=v;console.log([v.pct?'pct':'now',fresh?'fresh':'all',rn,rule,pick,hero].join(' ').padEnd(44),many({rooms,k,pick,hero,fresh,noTwoStat:rule=='noTwoStat',rule:rule.split(' ')[0]},20000))}
