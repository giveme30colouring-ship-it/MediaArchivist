'use strict';
const assert=require('node:assert/strict'),{parseOrigin}=require('./origin.js');
let n=0; const accepted=[
 ['https://example.invalid','https://example.invalid/',false],
 ['HTTPS://Example.INVALID:443/','https://example.invalid/',false],
 ['https://media.example.invalid:8443','https://media.example.invalid:8443/',false],
 ['https://10.1.2.3:8097','https://10.1.2.3:8097/',false],
 ['http://10.0.0.1','http://10.0.0.1/',true],
 ['http://172.16.1.2:8000','http://172.16.1.2:8000/',true],
 ['http://172.31.0.1','http://172.31.0.1/',true],
 ['http://192.168.1.2','http://192.168.1.2/',true],
 ['https://127.0.0.1','https://127.0.0.1/',false]
];
for(const [raw,origin,unencrypted] of accepted){assert.deepEqual(parseOrigin(raw),{origin,unencrypted});n++}
for(const raw of [null,'',' https://example.invalid','https://example.invalid ','https://a.invalid/a','https://a.invalid/?token=x','https://a.invalid/#a','https://user:pass@a.invalid','https://a.invalid:0','https://a.invalid:65536','https://a.invalid:0443','https://a..invalid','https://a.invalid.','https://a-invalid-.invalid','https://[::1]','https://127.1','https://0x7f000001','https://0177.0.0.1','https://256.0.0.1','https://a%2einvalid','https://a.invalid\\@evil.invalid','file:///tmp/x','javascript:alert(1)','http://example.invalid','http://127.0.0.1','http://172.15.0.1','http://172.32.0.1','http://192.169.0.1','https://é.invalid','https://a.invalid\n']){assert.equal(parseOrigin(raw),null,raw);n++}
console.log(JSON.stringify({cases:n,passed:n,network:false}));
