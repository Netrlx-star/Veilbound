import fs from 'fs'
const f="C:/Users/nsarh/source/repos/CrashOut/Netrlx-star/Veilbound/research_notes/Veilbound depth and challenge/gap_3.md"
let s=fs.readFileSync(f,'utf8');const r=(a,b)=>{if(s.split(a).length!=2)throw a;s=s.replace(a,()=>b)}
r("About 1,000 whole bot runs","About 1,190 whole bot runs")
r("It takes about 6 HH of healing a run from him and only 1 from the sword (more, about 3, once foes also stand firm).","It takes about 6 HH of healing a run from him, and 1 to 3 from the sword.")
r("- The rise in close calls from 18","- Left out of this count: the rows with half the hearts and the one with a renewed window. On seeds 1 to 24 alone, today's Wanderer loses 14.4 HH; compare every 24-run row with that.\n- The rise in close calls from 18")
r("returned 11.2 HH in 12 or more runs, about","returned 10.8 HH in 24 runs, about")
r("true for the sword, but it left out","plausible for the sword (I didn't run it alone there), but it left out")
r("One of about 90 test programs crashed at its end and is left out (12 runs of the dodging Bladesmith with plan A + B).","One test program crashed on floor 3 of a run, cause not looked into; its 12 runs (dodging Bladesmith, plan A + B, seeds 13 to 24) are left out.")
fs.writeFileSync(f,s)
