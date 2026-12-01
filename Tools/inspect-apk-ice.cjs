// Offline, read-only IL2CPP v39/ARM64 lookup using this Unity installation's
// GlobalMetadataFileInternals.h and MetadataDeserialization.cpp layouts.
// This is ordinary shell evidence, not an REA retained-evidence record.
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../Research/APK_ICE');
const meta = fs.readFileSync(path.join(root, 'global-metadata.dat'));
const elf = fs.readFileSync(path.join(root, 'libil2cpp.so'));
if (meta.readUInt32LE(0) !== 0xfab11baf || meta.readUInt32LE(4) !== 39) throw Error('Expected metadata v39');
const names = ['stringLiterals','stringLiteralData','strings','events','properties','methods','parameterDefaultValues','fieldDefaultValues','fieldAndParameterDefaultValueData','fieldMarshaledSizes','parameters','fields','genericParameters','genericParameterConstraints','genericContainers','nestedTypes','interfaces','vtableMethods','interfaceOffsets','typeDefinitions','images','assemblies','fieldRefs','referencedAssemblies','attributeData','attributeDataRanges','unresolvedIndirectCallParameterTypes','unresolvedIndirectCallParameterRanges','windowsRuntimeTypeNames','windowsRuntimeStrings','exportedTypeDefinitions'];
const h = Object.fromEntries(names.map((name, i) => { const p = 8 + i * 12; return [name, {offset:meta.readUInt32LE(p), size:meta.readUInt32LE(p+4), count:meta.readUInt32LE(p+8)}]; }));
const str = i => { const p = h.strings.offset + i; return meta.toString('utf8', p, meta.indexOf(0, p)); };
const u64 = p => Number(elf.readBigUInt64LE(p));
const sh = u64(40), shSize = elf.readUInt16LE(58), shCount = elf.readUInt16LE(60), shNames = elf.readUInt16LE(62);
const sections = Array.from({length:shCount}, (_,i) => { const p=sh+i*shSize; return {nameIndex:elf.readUInt32LE(p), type:elf.readUInt32LE(p+4), addr:u64(p+16), offset:u64(p+24), size:u64(p+32), entry:u64(p+56)}; });
const nameSection=sections[shNames];
for(const s of sections) { const p=nameSection.offset+s.nameIndex; s.name=elf.toString('utf8',p,elf.indexOf(0,p)); }
const vaOffset = va => { const s=sections.find(s=>s.type!==8&&va>=s.addr&&va<s.addr+s.size); if(!s)throw Error('Unmapped VA '+va.toString(16)); return s.offset+va-s.addr; };
const offsetVa = p => { const s=sections.find(s=>s.type!==8&&p>=s.offset&&p<s.offset+s.size); if(!s)throw Error('Unmapped offset'); return s.addr+p-s.offset; };
const reloc = new Map();
for(const section of sections.filter(s=>s.type===4)) for(let p=section.offset;p<section.offset+section.size;p+=24) {
  if(elf.readUInt32LE(p+8)===1027) reloc.set(u64(p),u64(p+16));
}
const pointer = va => reloc.get(va) ?? u64(vaOffset(va));
const moduleNameOffset = elf.indexOf(Buffer.from('Assembly-CSharp.dll\0'));
const moduleNameVa = offsetVa(moduleNameOffset);
const modules = [];
for(const [where,value] of reloc) if(value===moduleNameVa) {
  const p=vaOffset(where), count=elf.readUInt32LE(p+8), methods=pointer(where+16);
  if(count>100&&count<100000)modules.push({address:where, count, methods});
}
if(modules.length!==1)throw Error('Ambiguous Assembly-CSharp module: '+JSON.stringify(modules));
const gameModule=modules[0];
const addresses=Array.from({length:gameModule.count},(_,i)=>pointer(gameModule.methods+i*8));
const types=Array.from({length:h.typeDefinitions.count},(_,i)=>{
  const p=h.typeDefinitions.offset+i*82;
  return {index:i,name:str(meta.readUInt32LE(p)),namespace:str(meta.readUInt32LE(p+4)),byval:meta.readUInt32LE(p+8),parent:meta.readInt32LE(p+16),fieldStart:meta.readInt32LE(p+26),methodStart:meta.readInt32LE(p+30),methodCount:meta.readUInt16LE(p+58),fieldCount:meta.readUInt16LE(p+62),token:meta.readUInt32LE(p+78)};
});
const images=Array.from({length:h.images.count},(_,i)=>{
  const p=h.images.offset+i*36;
  return {name:str(meta.readUInt32LE(p)),typeStart:meta.readUInt16LE(p+8),typeCount:meta.readUInt32LE(p+10)};
});
const image=images.find(i=>i.name==='Assembly-CSharp.dll');
const inImage=type=>type.index>=image.typeStart&&type.index<image.typeStart+image.typeCount;
const methods=[];
for(const t of types.filter(inImage))for(let n=0;n<t.methodCount;n++){
  const index=t.methodStart+n,p=h.methods.offset+index*32,token=meta.readUInt32LE(p+20),paramStart=meta.readInt32LE(p+14),paramCount=meta.readUInt16LE(p+30);
  const params=Array.from({length:paramCount},(_,i)=>{const q=h.parameters.offset+(paramStart+i)*12;return {name:str(meta.readUInt32LE(q)),type:meta.readUInt32LE(q+8)};});
  methods.push({index,owner:t.namespace+'.'+t.name,name:str(meta.readUInt32LE(p)),token:'0x'+token.toString(16),address:addresses[(token&0xffffff)-1]||0,slot:meta.readUInt16LE(p+28),returnType:meta.readUInt32LE(p+6),params});
}
const out={artifact:{metadataVersion:39,source:'ordinary offline shell parser; no target execution'},image,module:gameModule,types:types.filter(inImage).map(t=>({...t,fields:Array.from({length:t.fieldCount},(_,i)=>{const p=h.fields.offset+(t.fieldStart+i)*12;return {name:str(meta.readUInt32LE(p)),type:meta.readUInt32LE(p+4)};})})),methods};
fs.writeFileSync(path.join(root,'assembly_gameplay_index.json'),JSON.stringify(out,null,2));
const usageAddresses=[0x7b68c10,0x7b65698,0x7b68bc0,0x7b68910];
const usage=usageAddresses.map(va=>{const cell=pointer(va),value=pointer(cell),kind=(value>>>29),index=(value&0x1ffffffe)>>>1;return {address:'0x'+va.toString(16),cell:'0x'+cell.toString(16),value:'0x'+value.toString(16),kind,index,method:kind===3?methods.find(m=>m.index===index):undefined};});
fs.writeFileSync(path.join(root,'metadata_usage_crosscheck.json'),JSON.stringify(usage,null,2));
const targets=new Map(methods.filter(m=>m.owner==='QueueGridSystem.Logic.dh'||(m.owner==='QueueGridSystem.Logic.QueueGridManager'&&['brm','brz','bra'].includes(m.name))).map(m=>[m.address,m.owner+'.'+m.name]));
const ordered=methods.filter(m=>m.address).sort((a,b)=>a.address-b.address);
const calls=[];
for(const s of sections.filter(s=>s.name==='il2cpp')) for(let p=s.offset;p<s.offset+s.size;p+=4) {
 const ins=elf.readUInt32LE(p); if((ins>>>26)!==0x25)continue;
 const va=s.addr+p-s.offset,target=va+((ins<<6)>>4);
 if(!targets.has(target))continue;
 let lo=0,hi=ordered.length;while(lo<hi){let mid=(lo+hi)>>>1;if(ordered[mid].address<=va)lo=mid+1;else hi=mid;}
 const prev=ordered[lo-1];
 calls.push({callsite:'0x'+va.toString(16),target:targets.get(target),ownerCandidate:prev&&prev.owner+'.'+prev.name,offset:prev&&va-prev.address});
}
fs.writeFileSync(path.join(root,'ice_direct_calls.json'),JSON.stringify(calls,null,2));
console.log(JSON.stringify({image,module:gameModule,sections:sections.map(s=>({name:s.name,va:'0x'+s.addr.toString(16),size:s.size}))},null,2));
for(const t of out.types.filter(t=>/Freeze|Frozen|^QueueGridSystem.Logic$/.test(t.name+' '+t.namespace)||t.namespace==='QueueGridSystem.Logic')) {
 console.log(JSON.stringify({...t,methods:methods.filter(m=>m.owner===t.namespace+'.'+t.name).map(m=>({...m,address:'0x'+m.address.toString(16)}))}));
}
