'use strict';
const PREFIX='media-archivist-public-companion-',CACHE=PREFIX+'v1';
const assets=['./','./index.html','./style.css','./origin.js','./app.js','./manifest.webmanifest','./art/MediaArchivist.ico','./art/app-icon-180.png','./art/app-icon-192.png','./art/app-icon-512.png','./art/Archivist.png','./art/Archivist-Busy.png','./art/Archivist-Happy.png','./art/Archivist-Relaxed.png','./art/Archivist-Searching.png','./art/Archivist-Warning.png'];
const allow=new Set(assets.map(p=>new URL(p,self.registration.scope).href));
self.addEventListener('install',e=>e.waitUntil(caches.open(CACHE).then(c=>c.addAll(assets))));
self.addEventListener('activate',e=>e.waitUntil(caches.keys().then(keys=>Promise.all(keys.filter(k=>k.startsWith(PREFIX)&&k!==CACHE).map(k=>caches.delete(k)))).then(()=>self.clients.claim())));
self.addEventListener('fetch',e=>{if(e.request.method==='GET'&&allow.has(e.request.url))e.respondWith(caches.open(CACHE).then(async c=>(await c.match(e.request))||fetch(e.request)));});
