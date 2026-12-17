const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');
const context={};vm.createContext(context);vm.runInContext(fs.readFileSync('Cloud/Code.gs','utf8'),context);
const ok={id:'a'.repeat(32),token:'b'.repeat(64),placeId:'ltu-chunan',mime:'image/jpeg',bytes:1000,seconds:0,caption:'校園'};
assert.equal(context.validateMeta(ok),null);
for(const mutation of [{placeId:'../private'},{token:'short'},{mime:'text/html'},{bytes:0},{bytes:11000000},{mime:'video/mp4',seconds:30},{caption:'a'.repeat(301)}])assert.ok(context.validateMeta({...ok,...mutation}),JSON.stringify(mutation));
const entry={owner:'owner-a',placeId:'ltu-chunan',deleted:false};
assert.equal(context.canDelete(entry,'owner-b'),false);assert.equal(context.canDelete(entry,'owner-a'),true);
assert.equal(context.canRetry(entry,'owner-b','ltu-chunan'),false);assert.equal(context.canRetry(entry,'owner-a','wrong'),false);assert.equal(context.canRetry(entry,'owner-a','ltu-chunan'),true);
console.log('Cloud validation and ownership: 13 checks passed');
// A quota persistence failure must never leave a feed entry pointing at trashed files.
const properties={}, files=[];
context.PropertiesService={getScriptProperties:()=>({getProperty:k=>properties[k]||null,getProperties:()=>({...properties}),setProperty:(k,v)=>{if(k==='daily')throw Error('quota storage unavailable');properties[k]=v;}})};
context.LockService={getScriptLock:()=>({tryLock:()=>true,releaseLock:()=>{}})};
context.Utilities={DigestAlgorithm:{SHA_256:1},computeDigest:()=>[1,2,3],formatDate:()=> '2026-10-29',base64Decode:()=>[255,216,255,0],newBlob:x=>x};
const folder={createFile:()=>{const f={trashed:false,getId:()=> 'file-'+files.length,setTrashed:v=>f.trashed=v};files.push(f);return f;}};
context.DriveApp={getFolderById:()=>({getFoldersByName:()=>({hasNext:()=>true,next:()=>folder})})};
assert.throws(()=>context.publish({...ok,bytes:4,data:'test',thumbnail:''}),/quota storage/);
assert.equal(Object.keys(properties).filter(k=>k.startsWith('post_')).length,0,'failed upload must not appear in feed');
assert.equal(files[0].trashed,true);
console.log('Cloud partial failure rollback: passed');
// A failed delete stays hidden from others but remains retryable by its owner.
for(const failingId of ['main','thumb']){
 const p={id:'c'.repeat(32),owner:'010203',placeId:'ltu-chunan',fileId:'main',thumbId:'thumb',createdAt:'2026-10-29',deleted:false};
 const db={['post_'+p.id]:JSON.stringify(p)};let fail=true;
 context.PropertiesService={getScriptProperties:()=>({getProperty:k=>db[k]||null,getProperties:()=>({...db}),setProperty:(k,v)=>db[k]=v,deleteProperty:k=>delete db[k]})};
 context.DriveApp={getFileById:id=>({setTrashed:()=>{if(fail&&id===failingId)throw Error('temporary Drive failure');}})};
 assert.throws(()=>context.remove({id:p.id,token:ok.token}),/temporary/);
 assert.equal(context.feed('ltu-chunan',ok.token,'').posts.length,1,'owner retains retry path');
 assert.equal(context.feed('ltu-chunan','','').posts.length,0,'pending delete is hidden from public feed');
 fail=false;assert.equal(context.remove({id:p.id,token:ok.token}).ok,true);assert.equal(context.feed('ltu-chunan',ok.token,'').posts.length,0);
}
console.log('Cloud failed delete recovery (main and thumbnail): passed');
