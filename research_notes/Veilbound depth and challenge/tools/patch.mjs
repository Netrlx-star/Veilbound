import fs from 'fs'
const src=fs.readFileSync('patch.py','utf8').replace(/\r/g,'')
const bench=src.match(/write\('''([\s\S]*?)'''\)/)[1]; fs.writeFileSync('scripts/Bench.cs',bench)
function sub(f,a,b){let s=fs.readFileSync(f,'utf8').replace(/\r\n/g,'\n');if(s.split(a).length!=2)throw f+' '+s.split(a).length+' '+a;fs.writeFileSync(f,s.split(a).join(b))}
const body=src.slice(src.indexOf("sub('scripts/enemies/BaseEnemy.cs'"))
const re=/sub\('([^']+)',\s*(?:'''([\s\S]*?)'''|'((?:[^'\\]|\\.)*)')\s*,\s*(?:'''([\s\S]*?)'''|'((?:[^'\\]|\\.)*)')\)/g
let m,n=0;const u=x=>x.replace(/\\n/g,'\n')
while(m=re.exec(body)){sub(m[1],m[2]??u(m[3]),m[4]??u(m[5]));n++}
sub('scripts/player/PlayerStats.cs','        CurrentHealth = Mathf.Min(CurrentHealth + amount, MaxHealth);','        CurrentHealth = Mathf.Min(CurrentHealth + amount, MaxHealth);\n        if (Bench.HeartCloses) RallyHealth = Mathf.Max(0, RallyHealth - amount);')
console.log(n)
