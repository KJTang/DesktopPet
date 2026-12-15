// Check published frame data and create a compact, transparent review reel.
const {PNG}=require('pngjs'), fs=require('node:fs'), path=require('node:path'), assert=require('node:assert/strict');
const species=process.argv[2] && process.argv[2]!=='--preview'?process.argv[2]:'mochi';
assert(['mochi','sprig','taro'].includes(species));
const root=path.resolve(__dirname,'../..'), asset=path.join(root,'Pets',species), preview=path.join(root,'Design/CatPreview');
const atlas=PNG.sync.read(fs.readFileSync(path.join(asset,'atlas.png')));
const motions=JSON.parse(fs.readFileSync(path.join(asset,'motions.json')));
const required='idle run wave jump pet drag fall land sleep eat chill blow catch bump study work watch play stretch curious full nap wake'.split(' ');
const extra='wall_grab climb climb_look wall_slide wall_jump hang peek pull_up sit_down sit_idle stand_up ledge_look balance surprise_fall'.split(' ');
required.push(...extra);
const frames=new Map(),ids=new Set(),last={};
assert.equal(atlas.width,1536);
assert(atlas.height===required.length*208 && atlas.height<=48*208);
for(const name of required){
  assert(motions[name]?.length,name);
  const grounds=[];
  for(const frame of motions[name]){
    const [cell,ms,dx,dy,angle,mx,my,tx,ty]=frame;
    assert(frame.length===9&&frame.every(Number.isInteger)&&ms>0);
    assert(cell>=0&&cell*192<atlas.width*atlas.height/208);
    assert(!ids.has(cell));ids.add(cell);
    const png=new PNG({width:192,height:208});
    PNG.bitblt(atlas,png,(cell%8)*192,Math.floor(cell/8)*208,192,208,0,0);
    const sample=(x,y)=>png.data[4*(192*y+x)+3];
    assert(sample(mx,my) && sample(tx,ty),name);
    assert.equal(Math.floor(cell/8),required.indexOf(name));
    let bottom=-1,left=192,right=-1,top=208;
    for(let i=3;i<png.data.length;i+=4)if(png.data[i]){
      assert.equal(png.data[i],255);
      bottom=Math.floor(i/(192*4));
      let x=(i>>2)%192;top=Math.min(top,bottom);left=Math.min(left,x);right=Math.max(right,x);
    }
    if(extra.includes(name)){
      assert(top>0&&left>0&&right<191&&bottom<207,name);
      const flipped=new Uint8Array(192*208);
      for(let y=0;y<208;y++)for(let x=0;x<192;x++)flipped[y*192+191-x]=sample(x,y);
      for(const mirror of [false,true]){
        const alpha=mirror?(x,y)=>flipped[y*192+x]:sample;
        const point=x=>mirror?191-x:x;
        assert(alpha(point(mx),my)&&alpha(point(tx),ty),name);
        if(['wall_grab','climb','climb_look','wall_slide','hang','peek'].includes(name)){
          assert.equal(left,24);
          // The reflected vertical wall is at 168, so pixel 167 contacts it.
          const contact=mirror?167:24;
          const occupied=x=>Array.from({length:208},(_,y)=>alpha(x,y)).some(Boolean);
          assert(occupied(contact)&&!occupied(contact+(mirror?1:-1)));
        }
        if(['hang','peek'].includes(name)||(name==='pull_up'&&grounds.length===0))
          assert(alpha(point(24),70),name);
        if(name==='sit_idle')assert(alpha(96,168)&&bottom>184&&ty>168);
      }
    }
    if(['idle','sleep','wave','study','work','ledge_look','balance','surprise_fall'].includes(name))assert.equal(bottom,197);
    grounds.push(bottom);frames.set(cell,png);
  }
  last[name]=grounds;
}
assert(Math.min(...last.jump)<170);
for(const [a,b] of [['sit_down','sit_idle'],['stand_up','idle']])
  assert(frames.get(motions[a].at(-1)[0]).data.equals(frames.get(motions[b][0][0]).data));
assert(Math.min(...last.pull_up)<182);
assert(motions.sit_idle.some(([cell])=>!frames.get(cell).data.equals(frames.get(motions.sit_idle[0][0]).data)));
console.log('Validated',required.length,'actions,',ids.size,'published frames');
if(process.argv.includes('--preview')){
  assert.equal(species,'mochi','Use samples.cjs for a preview of all characters');
  const sharp=require('sharp');
  const review='idle wave run jump pet eat play drag fall land nap sleep sleep wake'.split(' ').flatMap(m=>motions[m]);
  const png=new PNG({width:192*8,height:208*3});
  for(const [row,name] of ['run','drag','jump'].entries())
    motions[name].forEach(([id],i)=>PNG.bitblt(frames.get(id),png,0,0,192,208,i*192,row*208));
  fs.mkdirSync(preview,{recursive:true});
  fs.writeFileSync(path.join(preview,'portrait.png'),PNG.sync.write(frames.get(0)));
  sharp(path.join(asset,'atlas.png')).resize(768,null,{kernel:'nearest'}).toFile(path.join(preview,'pose-sheet.png'));
  sharp(path.join(asset,'atlas.png')).extract({left:0,top:23*208,width:1536,height:extra.length*208})
    .resize(768,null,{kernel:'nearest'}).toFile(path.join(preview,'exploration.png'));
  require('./preview.cjs')(motions,frames,sharp,path.join(root,'docs/exploration.gif'));
  sharp(PNG.sync.write(png)).resize(768,null,{kernel:'nearest'}).toFile(path.join(preview,'motion.png'));
  const pixels=Buffer.concat(review.map(([id])=>frames.get(id).data));
  sharp(pixels,{raw:{width:192,height:208*review.length,pageHeight:208,channels:4}})
    .gif({loop:0,delay:review.map(([,ms])=>ms),dither:0,effort:3}).toFile(path.join(preview,'mochi.gif'));
}
