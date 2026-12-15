// Isolated preview. The paths here demonstrate animation anchors, not the
// desktop's collision solver. Frame art always comes from the published sheet.
module.exports=function preview(motions,frames,sharp,file){
  const W=448,H=424,wall=258,rim=206,floor=416,seat=141;
  const data=[],ms=[];
  function frame(id,delay,x,y,windowHeight=180){
    const pixels=Buffer.alloc(W*H*4);
    const rect=(x,y,w,h,color)=>{
      for(let j=y;j<y+h;j++)for(let i=x;i<x+w;i++)pixels.writeUInt32BE(color,(j*W+i)*4);
    };
    if(windowHeight){
      const left=18,top=rim+180-windowHeight;
      function pane(x,y,w,h,c){
        rect(x+6,y,w-12,h,c);rect(x,y+6,w,h-12,c);rect(x+3,y+3,w-6,h-6,c);
      }
      pane(left,top,240,windowHeight,0x352940ff);
      pane(left+4,top+4,232,windowHeight-8,0xfaf0d5ff);
      if(windowHeight>=60){
        [0xfa7965ff,0xf9b746ff,0x54bc9fff].forEach((c,i)=>rect(left+14+i*15,top+12,9,9,c));
        rect(left+8,top+28,224,windowHeight-36,0x544667ff);
      }
      if(windowHeight>=120){
        rect(left+8,top+68,224,windowHeight-76,0x655685ff);
        for(const [i,j] of [[26,55],[140,72],[160,53],[56,95],[210,90],[91,61],[110,91]]){
          rect(left+i-1,top+j-4,3,11,0xffdf9aff);
          rect(left+i-5,top+j,11,3,0xffdf9aff);
        }
      }
      if(windowHeight===180){
        for(let i=0;i<14;i++){
          const h=[30,28,40,50,38,35,47,49,68,50,68,72,67,55][i];
          rect(left+8+i*16,top+172-h,16,h,0x423759ff);
          if(i%3!==1)rect(left+13+i*16,top+182-h,6,7,0xffcb85ff);
        }
      }
    }
    const src=frames.get(id).data;
    for(let j=0;j<208;j++)for(let i=0;i<192;i++){
      const pos=(j*192+i)*4;
      if(!src[pos+3])continue;
      const xx=Math.round(x)+i,yy=Math.round(y)+j;
      if(xx<0||xx>=W||yy<0||yy>=H)throw Error('Preview clipped frame '+id);
      pixels.writeUInt32BE(src.readUInt32BE(pos),(yy*W+xx)*4);
    }
    data.push(pixels);ms.push(delay);
  }
  function sequence(name,placement,speed=1){
    motions[name].forEach(([id,delay],i,seq)=>{
      frame(id,Math.max(20,Math.round(delay/speed/10)*10),...placement(i/(seq.length-1),i));
    });
  }
  const ground=()=>[wall-24,floor-197],hanging=()=>[wall-24,rim-70],sitting=()=>[seat-96,rim-168];
  const rise=floor-197-(rim-70);
  sequence('wall_grab',ground);
  sequence('climb',p=>[wall-24,floor-197-rise*p/2]);
  sequence('climb_look',()=>[wall-24,floor-197-rise/2],1.5);
  sequence('climb',p=>[wall-24,floor-197-rise*(1+p)/2]);
  sequence('hang',hanging,1.5);
  sequence('peek',hanging);
  sequence('pull_up',p=>{
    const t=p*p*(3-2*p);
    return [wall-24-(wall-24-seat+96)*t,rim-70-127*t-28*Math.sin(Math.PI*t)];
  });
  sequence('sit_down',p=>[seat-96,rim-197+29*p]);
  sequence('sit_idle',sitting);sequence('sit_idle',sitting);
  sequence('stand_up',p=>[seat-96,rim-168-29*p]);
  sequence('balance',p=>[seat-96+Math.round(10*Math.sin(p*2*Math.PI)),rim-197]);
  sequence('surprise_fall',(p,i)=>[seat-96+(wall-24-seat+96)*p,rim-197+(floor-rim)*p*p,[180,120,60,0,0,0][i]]);
  sequence('land',()=>[...ground(),0]);
  sequence('idle',(p,i)=>[...ground(),[0,0,0,60,120,180,180,180][i]]);
  sharp(Buffer.concat(data),{raw:{width:W,height:H*data.length,pageHeight:H,channels:4}})
    .gif({loop:0,delay:ms,dither:0,effort:3}).toFile(file);
};
