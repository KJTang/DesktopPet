// Generate the public pack gallery from published frames without a running desktop.
const path=require('node:path'),fs=require('node:fs'),{PNG}=require('pngjs'),sharp=require('sharp');
const root=path.resolve(__dirname,'../..');
const ids=['mochi','sprig','taro'];
const clips=['idle','wave','jump','sit_idle','stand_up','pet','nap','sleep','wake'];
const pets=ids.map(id=>{
  const dir=path.join(root,'Pets',id);
  const atlas=PNG.sync.read(fs.readFileSync(path.join(dir,'atlas.png')));
  const motion=JSON.parse(fs.readFileSync(path.join(dir,'motions.json'),'utf8'));
  function draw(out,key,t,x,y){
    const seq=motion[key], i=Math.min(seq.length-1,Math.floor(seq.length*t));
    const index=seq[i][0];
    PNG.bitblt(atlas,out,index%8*192,Math.floor(index/8)*208,192,208,x,y);
  }
  return {id,draw};
});
const frames=[],delay=[];
for(const key of clips){
  for(let j=0;j<8;j++){
    const frame=new PNG({width:192*3,height:208});
    pets.forEach((p,i)=>p.draw(frame,key,j/8,192*i,0));
    frames.push(frame.data);
    delay.push(({idle:210,jump:100,sleep:320,sit_idle:190})[key]||135);
  }
}
fs.mkdirSync(path.join(root,'docs'),{recursive:true});
sharp(Buffer.concat(frames),{raw:{width:192*3,height:208*frames.length,channels:4,pageHeight:208}})
  .gif({loop:0,delay,dither:0,effort:4}).toFile(path.join(root,'docs/samples.gif'))
  .catch(err=>{console.error(err);process.exitCode=1});
if(process.argv.includes('--inspect')){
  const keys=['idle','sleep','hang','sit_idle','play','climb'];
  const still=new PNG({width:192*keys.length,height:208*3});
  pets.forEach((p,y)=>keys.forEach((k,x)=>p.draw(still,k,x===0?0:.45,x*192,y*208)));
  fs.mkdirSync(path.join(root,'artifacts'),{recursive:true});
  fs.writeFileSync(path.join(root,'artifacts','gallery.png'),PNG.sync.write(still));
}
