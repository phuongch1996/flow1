const fs=require('node:fs'), path=require('node:path');
const root=path.resolve(__dirname,'../Research/APK_ICE');
const d=JSON.parse(fs.readFileSync(path.join(root,'assembly_gameplay_index.json')));
const names=new Map();
for(const m of d.methods) if(m.address) names.set(m.address,[...(names.get(m.address)||[]),m.owner+'.'+m.name]);
for(const name of process.argv.slice(2)) {
 const raw=fs.readFileSync(path.join(root,name));
 const input=raw.toString(raw[0]===255&&raw[1]===254?'utf16le':'utf8').replace(/^\uFEFF/,'');
 const lines=input.split(/\r?\n/).map(l=>{
  const own=l.match(/^\s*([0-9a-f]+):/), call=l.match(/\b(?:b|bl)\s+0x([0-9a-f]+)/);
  const header=own&&names.get(parseInt(own[1],16));
  const target=call&&names.get(parseInt(call[1],16));
  return (header?'\n// '+header.join(', ')+'\n':'')+l+(target?' // '+target.join(', '):'');
 });
 fs.writeFileSync(path.join(root,name.replace('.txt','-annotated.txt')),lines.join('\n'));
}
