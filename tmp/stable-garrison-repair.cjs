const fs = require('fs');
const path = require('path');
const root = 'Content.CMU/Resources/Maps/CMU14/Planets/StableGarrison';
for (const name of fs.readdirSync(root).filter(n => /^StableGarrisonMultiZ(?:-1|[0-4])\.yml$/.test(n))) {
 const file = path.join(root,name); let data=fs.readFileSync(file,'utf8'); let areas=0, invalid=0, lamp=0;
 data=data.replace(/^      areaEntities:\n((?:        [^\n]+\n)+)/gm,(whole,body)=>{const lines=body.trimEnd().split('\n');if(!lines.every(x=>/^        -?\d+,-?\d+: \S+$/.test(x))) throw Error(`Unexpected area cache in ${name}`);areas+=lines.length;return '      areaEntities: {}\n';});
 data=data.replace(/^(          ents:)\n((?:          - [^\n]+\n)+)/gm,(whole,header,body)=>{const rows=body.split('\n').filter(Boolean);const valid=rows.filter(x=>x!=='          - invalid');invalid+=rows.length-valid.length;if(rows.length===valid.length)return whole;return valid.length?header+'\n'+valid.join('\n')+'\n':header+' []\n';});
 data=data.replace(/^(      (?:toggleActionEntity|map):) invalid$/gm,(_,h)=>{invalid++;return h+' null'});
 if(name==='StableGarrisonMultiZ1.yml') data=data.replace(/(^  - uid: 107371\n[\s\S]*?)(?=^  - uid: \d+\n|^- proto:)/m,(block)=>{let a=block.replace('toggleActionEntity: 10985','toggleActionEntity: null').replace('          ents:\n          - 10985\n','          ents: []\n');if(a===block||a.includes('10985'))throw Error('Unexpected lamp structure');lamp++;return a});
 fs.writeFileSync(file,data);console.log(`${name}: removed ${areas} stale area cache entries, ${invalid} invalid references, repaired ${lamp} lamp`);
}
