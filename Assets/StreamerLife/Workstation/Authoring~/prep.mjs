import {NodeIO} from '@gltf-transform/core';
import {ALL_EXTENSIONS} from '@gltf-transform/extensions';
import {MeshoptDecoder} from 'meshoptimizer';
import fs from 'node:fs/promises';import {join} from 'node:path';import {execFileSync} from 'node:child_process';
await MeshoptDecoder.ready;
const io=new NodeIO().registerExtensions(ALL_EXTENSIONS).registerDependencies({'meshopt.decoder':MeshoptDecoder});
for (const slug of process.argv.slice(2)){
const doc=await io.read(slug+'.glb'), root=doc.getRoot(), dir=join('unpacked',slug); await fs.mkdir(dir,{recursive:true});
for (const e of root.listExtensionsUsed()) if (e.extensionName==='EXT_meshopt_compression') e.dispose();
const data=await io.writeJSON(doc,{basename:'raw',format:'GLTF'});
for (const [k,v] of Object.entries(data.resources)){await fs.writeFile(join(dir,k),v)}
await fs.writeFile(join(dir,'raw.gltf'),JSON.stringify(data.json));
for(const [i,t] of data.json.images?.entries()??[]){
 const src=join(dir,t.uri);
 if(t.uri.endsWith('.ktx2')) execFileSync(process.env.KTX_CLI || 'ktx',['extract','--transcode','rgba8',src,join(dir,'t'+i+'.png')])
}
console.log(slug,data.json.meshes.length,data.json.images?.map(x=>x.uri)||[]);
}
