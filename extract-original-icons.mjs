import {readFile,writeFile} from 'node:fs/promises';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';
const ico=await readFile(new URL('artwork/MediaArchivist.ico',import.meta.url));
assert.equal(createHash('sha256').update(ico).digest('hex'),'ec1b57a97aa6345409541c4da7d120f4f4b79a917745b2ef37f87f9f87a122e8');
assert.equal(ico.readUInt16LE(0),0);assert.equal(ico.readUInt16LE(2),1);
const frames=new Map();
for(let i=0;i<ico.readUInt16LE(4);i++){let o=6+i*16,w=ico[o]||256,h=ico[o+1]||256,n=ico.readUInt32LE(o+8),p=ico.readUInt32LE(o+12);assert.equal(w,h);assert(p+n<=ico.length);let png=ico.subarray(p,p+n);assert.equal(png.subarray(0,8).toString('hex'),'89504e470d0a1a0a');assert.equal(png.readUInt32BE(16),w);assert.equal(png.readUInt32BE(20),h);frames.set(w,png)}
for(const n of [16,32,48,128]){const png=frames.get(n);assert(png);await writeFile(new URL('extension/icons/'+n+'.png',import.meta.url),png);console.log(n+' original embedded PNG '+createHash('sha256').update(png).digest('hex'))}
