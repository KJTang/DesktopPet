// Shared pixel animation rig. Run with Node + pngjs; optional argument sprig or taro.
// Each pose is drawn natively on a 48 x 52 grid. The published atlas is 4x.
const {PNG}=require('pngjs'), fs=require('node:fs'), path=require('node:path'), assert=require('node:assert/strict');
const species=process.argv[2]||'mochi';
assert(['mochi','sprig','taro'].includes(species), 'Choose mochi, sprig or taro');
const friend=species==='mochi'?null:require('./characters.cjs')(species);
const out=path.resolve(__dirname,'../../Pets',species);
const palette={
  k:'442738',b:'713b38',m:'a65135',o:'e67235',g:'ffa745',h:'ffd572',
  p:'ff9087',r:'d45569',c:'ffcead',a:'f1b990',s:'ffe0ba',w:'fff6e2',
  i:'2f2130',e:'a45536',u:'ffffff',t:'1aa9a0',l:'78efc6',d:'11626c',y:'ffdf4a'
};
const colors=Object.fromEntries(Object.entries({...palette,...friend?.palette}).map(([k,c])=>[k,Buffer.from(c+'ff','hex')]));
const round=Math.round, len=Math.hypot;
function pose(opt){
  const {x=0,y=0,lean=0,head=0,gaze=0,ear=0,earR=ear,face='normal',mouth='smile',
         tail=0,knee=0,paw=0,pawR=0,foot=0,footR=0,sit=0,tuck=0,sway=0,tilt=0}=opt;
  const field=new Map(); let layer=new Map(),mask;
  const key=(x,y)=>round(x)+round(y)*128;
  function px(x,y,c){let idx=key(x,y);if(!mask||mask.has(idx))layer.set(idx,c)}
  function box(x,y,w,h,c){for(let i=0;i<w;i++)for(let j=0;j<h;j++)px(x+i,y+j,c)}
  function oval(x,y,w,h,c){
    for(let j=-h;j<=h;j++)for(let i=-w;i<=w;i++)if((i/(w+.35))**2+(j/(h+.35))**2<=1)px(x+i,y+j,c);
  }
  function stroke(c,r,...pts){
    let [x1,y1]=pts;
    for(let i=2;i<pts.length;i+=2){
      let x2=pts[i],y2=pts[i+1],n=Math.ceil(len(x2-x1,y2-y1))||1;
      for(let j=0;j<=n;j++)oval(x1+(x2-x1)*j/n,y1+(y2-y1)*j/n,r,r,c);
      x1=x2;y1=y2;
    }
  }
  function shade(){mask=new Map(layer)}
  function paint(outline='k'){
    if(outline)for(let i of layer.keys())for(let j of [i-1,i+1,i-128,i+128])if(!layer.has(j))field.set(j,outline);
    for(let [k,v] of layer)field.set(k,v);
    mask=null;layer=new Map();
  }
  const base=45+y, bodyY=36+y+knee, bodyX=23+x+sit;
  const active=opt.air||opt.run;
  const rig=opt.rig;
  const [X,Y]=rig?.head??[19+x+lean,21+y+knee+head];
  // Curled tail. Rings move with the path instead of scrolling across the pixels.
  const trail=rig?.tail??[[29+x,bodyY+4],[36+x,bodyY+4],[41+x,bodyY+1],[42+x+round(tail/2),bodyY-4+round(tuck/2)],[39+x+tail,25+y+round(knee*.9)+tuck]];
  const pen={px,box,oval,stroke,shade,paint,X,Y,tilt,face,mouth,gaze,sway,ear,earR,tail,opt};
  const [tailX,tailY]=friend?friend.tail(pen,trail):trail.at(-1);
  if(!friend){
  for(let i=1;i<trail.length;i++)stroke('o',3,...trail[i-1],...trail[i]);
  shade();for(let i=1;i<trail.length;i++)stroke('g',2,...trail[i-1],...trail[i]);
  if(rig){
    for(let i=1;i<=2;i++){
      let [ax,ay]=trail[i-1],[cx,cy]=trail[i+1],[tx,ty]=trail[i];
      let r=4/(len(cx-ax,cy-ay)||1),dx=(cy-ay)*r,dy=(ax-cx)*r;
      stroke('o',1,tx+dx,ty+dy,tx-dx,ty-dy);
    }
  }else{
    stroke('o',1,35+x,bodyY-1,39+x,bodyY+8);stroke('o',1,37+x,bodyY-5,47+x,bodyY-1);
  }
  oval(tailX,tailY,3,3,'s');oval(tailX,tailY-1,2,2,'w');paint();
  }
  // Feet behind the body, useful for the opposite-phase run cycle.
  function footPad(fx,fy){
    oval(fx,fy,4,3,'a');oval(fx,fy-1,4,3,'w');px(fx-2,fy+2,'s');px(fx,fy+2,'s');paint();
  }
  // On a ledge, the torso, elbows and knees use independent control points.
  function limb({path,pad=false,leg=false,reach=false}){
    const [tx,ty]=path.slice(-2);
    stroke(leg?'o':'a',reach?2:3,...path);
    shade();stroke(leg?'g':'w',reach?1:2,...path);
    if(reach)stroke('w',1,...path.map((v,i)=>i%2?v-1:v+1));
    mask=null;
    oval(tx,ty,3,3,'s');oval(tx,ty-1,3,2,'w');
    if(pad){
      oval(tx,ty+1,1,1,'p');px(tx-2,ty-1,'p');px(tx,ty-2,'p');px(tx+2,ty-1,'p');
    }else if(reach){
      px(tx-1,ty,'a');px(tx-2,ty,'a');px(tx-1,ty+2,'a');px(tx-2,ty+2,'a');
    }else{
      px(tx-1,ty+1,'a');px(tx+1,ty+1,'a');
    }
    paint();
  }
  const feet=[[15+x+foot,base-(opt.lift||0)],[30+x+footR,base-(opt.liftR||0)]];
  if(rig)rig.back.forEach(limb);
  else if(active)footPad(...feet[0]);
  const [cx,belly,bw,bh]=rig?.body??[bodyX,round((base+bodyY)/2)-(active?2:0),11+sit,Math.max(4,7-round(knee/2))-(active?1:0)];
  const stripe=rig?belly-4:bodyY;
  oval(cx,belly,bw,bh,'o');
  shade();oval(cx-1,belly-1,bw,rig?bh:7,'g');
  stroke('o',1,cx+6,stripe,cx+12,stripe-1);
  stroke('o',1,cx+8,stripe+3,cx+12,stripe+4);
  oval(cx-4,belly,bw-1,rig?bh:7,'s');oval(cx-4,belly-2,bw-3,rig?bh:7,'w');paint();
  if(friend)friend.back(pen,cx,belly);
  if(rig)rig.middle.forEach(limb);
  else{
    if(!active)footPad(...feet[0]);
    footPad(...feet[1]);
  }
  function hand(right,up){
    const hx=(right?28:13)+x+((right?opt.rx:opt.lx)||0),hy=40+y-up;
    const sx=(right?26:14)+x,sy=bodyY-2;
    stroke('a',3,sx,sy,hx,hy);shade();stroke('w',2,sx,sy-1,hx,hy-1);mask=null;
    oval(hx,hy,3,3,'s');oval(hx,hy-1,3,2,'w');
    if(up>=5||opt.pads){
      oval(hx,hy+1,1,1,'p');px(hx-2,hy-1,'p');px(hx,hy-2,'p');px(hx+2,hy-1,'p');
    }else {px(hx-1,hy+1,'s');px(hx+1,hy+1,'s')}
    paint();
  }
  if(!rig&&!opt.front)hand(false,paw);
  if(!rig&&!opt.rightFront)hand(true,pawR);
  let mx=X-3+gaze,my=Y+5+sway;
  if(friend) [mx,my]=friend.head(pen,rig?.collar??[X+1,bodyY-1]);
  else {
  // Sea-glass collar and brass bell.
  const [bx,by]=rig?.collar??[X+1,bodyY-1];
  stroke('d',1,bx-7,by-2,bx+2,by,bx+9,by-2);stroke('t',1,bx-7,by-3,bx+2,by-1,bx+9,by-3);
  stroke('l',0,bx-5,by-4,bx+1,by-2);paint();
  oval(bx,by+1,2,2,'o');oval(bx,by,2,1,'y');px(bx-1,by,'u');px(bx,by+2,'m');paint('b');
  // Ears articulate separately. Offset the ear tips down for a sleepy expression.
  for(const f of [-1,1]){
    const ax=X+f*10,ay=Y-5+tilt*f,down=f===1?earR:ear;
    const tx=ax+f*(2+down),ty=ay-9+down;
    for(let j=0;j<=9;j++){
      let v=j/9,cx=tx+(ax-tx)*v,cy=ty+(ay-ty)*v,rad=round(1+4*v);
      box(cx-rad,cy,2*rad+1,2,'o');box(cx-rad+1,cy,2*rad-1,1,'g');
      if(j>=3&&j<9){box(cx-rad+2,cy,2*rad-3,1,j===3?'r':'p');px(cx-rad+2,cy,'c')}
    }paint();
  }
  // Head shape, ginger cap, striped orange cheek, and white blaze.
  oval(X,Y-1,13,10,'s');oval(X,Y+3,14,7,'s');
  shade();
  oval(X,Y-1,14,10,'w');oval(X-2,Y+2,13,7,'w');
  oval(X+9,Y-5+tilt,10,10,'o');oval(X+8,Y-7+tilt,10,10,'g');
  oval(X-10,Y-8-tilt,7,7,'g');
  stroke('o',1,X-11,Y-10,X-9,Y-6);stroke('o',1,X+3,Y-12,X+2,Y-7);
  stroke('o',1,X+8,Y-11,X+7,Y-7);
  stroke('o',1,X+9,Y-2+tilt,X+15,Y-4+tilt);
  stroke('o',0,X+10,Y+1+tilt,X+15,Y+1+tilt);
  oval(X-2,Y+4,8,5,'w');
  px(X-6,Y-8,'h');box(X+5,Y-9,2,1,'h');paint();
  // Eyes, cheeks and whiskers.
  for(let f of [-1,1]){
    let ex=X-3+f*6+gaze,ey=Y+1+sway+f*tilt;
    box(ex-1+f,ey+4,4,1,'p');px(ex+f,ey+5,'c');
    if(face==='closed'||face==='joy'){
      const q=face==='joy'?-1:1;
      stroke('k',0,ex-2,ey+1,ex-1,ey+1+q,ex+1,ey+1+q,ex+2,ey+1);
    }else if(face==='blink'){
      box(ex-2,ey+1,5,1,'k');
    }else if(face==='squint'){
      stroke('k',0,ex+f,ey-1,ex-f,ey+1,ex+f,ey+3);
    }else {
      let wide=face==='wide';
      oval(ex,ey,wide?3:2,wide?3:2,'i');box(ex-1,ey-2,3,5,'i');
      box(ex-1,ey-1,wide?2:1,wide?2:1,'u');box(ex,ey+1,2,1,'e');px(ex+1,ey+1,'h');
    }
    const wx=X+f*12,wy=Y+5+f*tilt;
    stroke('b',0,wx,wy-1,wx+4*f,wy-2);stroke('b',0,wx,wy+1,wx+3*f,wy+2);
  }
  box(mx-1,my-2,3,1,'r');px(mx,my-1,'b');
  if(mouth==='o'){oval(mx,my+1,1,1,'k');px(mx,my+2,'p')}
  else if(mouth==='open'||mouth==='lick'){
    oval(mx,my+1,2,2,'k');box(mx-1,my+1,3,2,'p');
    if(mouth==='lick'){box(mx-1,my+2,3,2,'p');px(mx,my+4,'r')}
  }else if(mouth==='flat')box(mx-1,my,3,1,'b');
  else {px(mx,my,'b');px(mx-2,my,'b');px(mx-1,my+1,'b');px(mx+1,my+1,'b');px(mx+2,my,'b')}
  paint(null);
  }
  if(opt.front)hand(false,paw);
  if(opt.rightFront)hand(true,pawR);
  if(rig)rig.front.forEach(limb);
  const pixels=[];
  for(const [i,c] of field){
    let a=((i+64)%128+128)%128-64,b=(i-a)/128;
    assert(a>=0&&a<48&&b>=(friend?1:0)&&b<=(rig?51:49),JSON.stringify({a,b,opt}));
    pixels.push([a,b,colors[c]]);
  }
  return {pixels,anchors:[mx*4+2,my*4,tailX*4+2,tailY*4]};
}

const clips={};
function clip(name,ms,list){
  clips[name]=list.map((p,i)=>[Array.isArray(ms)?ms[i]:ms,p]);
}
const joy={face:'joy',mouth:'open'},blink={face:'blink'},closed={face:'closed'},wide={face:'wide'};
const lift={front:true,paw:8,lx:-4},crouch={knee:3,head:1,ear:1},stretch={knee:3,head:3,ear:1,lx:-6,paw:-4,rx:-5,pawR:-4};
const z={knee:5,head:6,ear:2,earR:3,lean:0,face:'closed',tuck:8,sit:1,lx:-3,paw:-4,rx:-2,pawR:-4};
const curl={...z,head:7,tail:-2,tuck:10};
const air={air:true,front:true,rightFront:true,pads:true,lx:-4,rx:5,paw:5,pawR:6};
const read={head:2,sway:1,lean:-1,ear:1,knee:1};
const paws={front:true,rightFront:true,paw:7,pawR:7,lx:0,rx:-5};
const shy={...paws,paw:9,pawR:10,rx:-6,ear:2,head:1};
clip('idle',[320,240,130,90,120,240,250,320],[{},{head:-1,tail:2},{ear:1,tail:1},{...blink,tail:-1},{...closed,earR:1,tail:-2},{knee:1,tail:-2},{tail:-1},{earR:1}]);
clip('run',[90,75,85,80,90,75,85,80],Array.from({length:8},(_,i)=>{
  const s=Math.sin(i*Math.PI/4),c=Math.cos(i*Math.PI/4),rise=[0,-1,-3,-2,0,-1,-3,-2][i];
  return {run:true,y:rise,head:1,lean:-1,ear:1,earR:1+(rise<-1),tail:round(2*c),tuck:2+round(s*3),
    foot:round(5*s),footR:round(-4*s),lift:round(Math.max(0,c)*3),liftR:round(Math.max(0,-c)*3),
    lx:round(-4*s)-1,rx:round(4*s),paw:round(Math.max(0,-c)*4),pawR:round(Math.max(0,c)*4),
    mouth:rise===-3?'open':'smile'};
}));
clip('wave',[95,115,100,130,100,145,110,120],[{head:-1},{...lift},{...lift,paw:12,lx:-5,tail:2},
  {...lift,paw:14,lx:-7,...joy,earR:1},{...lift,paw:12,lx:-4,...joy},{...lift,paw:14,lx:-7,...joy,earR:1},
  {...lift,paw:8,lx:-4,face:'joy'},{paw:2}]);
clip('jump',[120,90,80,90,105,90,100,130],[{...crouch,...blink},{...air,y:-2},{...air,y:-5,ear:1,...wide},
  {...air,y:-8,ear:3,head:1,...joy,foot:-2,footR:2},{...air,y:-7,ear:3,head:1,...joy,tail:2,lift:2,liftR:2},
  {...air,y:-2,ear:2,tail:1},{...crouch,...closed},{knee:1}]);
clip('pet',[110,160,175,180,145,170,190,150],[{...blink},{...closed,head:-1,ear:1},{...joy,head:-2,lean:-1,ear:2,tail:1},
  {...joy,head:-1,ear:3,lean:-1,tilt:1,tail:2},{...closed,head:0,ear:2,lean:1,tail:0},
  {...joy,head:-2,ear:2,lean:2,tail:-1,tilt:-1},{...closed,head:-1,ear:1,lean:1,tail:-2},{face:'joy'}]);
clip('drag',[105,125,115,135,105,125,115,135],Array.from({length:8},(_,i)=>{
  const s=round(2*Math.sin(i*Math.PI/4));
  return {...air,y:-2,...wide,mouth:'o',ear:2,earR:1,paw:6+s,pawR:6-s,lx:-4-s,rx:4-s,foot:s,footR:s,lift:2+s,liftR:2-s,tail:-s,tuck:5+s};
}));
clip('fall',115,[{...air,...wide,ear:1,mouth:'o',foot:-2,footR:2},{...air,...wide,ear:2,paw:8,rx:6,mouth:'o',tail:-1},
  {...air,...wide,ear:1,earR:3,mouth:'o',tail:-2,foot:-1,footR:2},{...air,face:'squint',earR:1,pawR:8,tail:-1,mouth:'o'}]);
clip('land',[100,150,110,140,130,140],[{...crouch,...closed},{...stretch,face:'squint',tuck:5},{...crouch,ear:2,...blink},{head:-1,tail:2},{...blink,tilt:-1},{}]);
clip('sleep',[420,340,200,280,380,230,215,345],[curl,{...curl,tail:-3,tuck:9},{...z,tail:-2},{...z,tail:-1,mouth:'o'},
  {...z,earR:2,tail:-1,mouth:'o'},{...z,tail:-2},{...curl,ear:3},{...curl,ear:2,tail:-3}]);
clip('eat',[105,155,115,140,110,125,165,155],[{...read},{...read,mouth:'open',knee:2},{...paws,...closed,head:3,ear:1},
  {...paws,face:'joy',mouth:'o',head:1},{...shy,...closed},{...paws,face:'joy',head:1,mouth:'o'},
  {face:'joy',mouth:'lick',head:-1},{...closed}]);
clip('chill',[120,90,80,75,85,75,100,185],[{...wide,mouth:'o'},{...shy,face:'squint',x:-1},{...shy,face:'squint',x:1},
  {...shy,face:'squint',x:-1},{...shy,face:'squint',x:1},{...shy,face:'squint',x:-1},{...shy,...blink},{...wide,mouth:'o'}]);
clip('blow',[110,130,150,130,110,180],[{...blink},{...crouch,...closed},{head:-1,mouth:'o',lean:-1},{...wide,mouth:'o',lean:1},
  {mouth:'o',lean:1,tail:-1},{...blink}]);
clip('catch',[100,125,100,110,155,160,95],[{...read},{...crouch},{...lift,paw:10,lean:-1,...wide},
  {...paws,...wide,lx:-5,rx:-10,lean:-1},{...paws,...joy,lx:-4,rx:-8},{...paws,...joy,ear:1},{...blink}]);
clip('bump',[100,90,80,125,125,160],[{...crouch,...blink},{...air,y:-2,ear:1},{...air,y:-5,ear:2,face:'squint'},
  {...air,y:-3,ear:1,...joy},{...crouch},{...joy}]);
clip('study',[460,345,180,125,250,170,120,260],[read,{...read,gaze:2},{...read,gaze:3,tail:2},{...read,...blink},
  {...read,lean:0,tail:-2},{...read,lean:1,pawR:5,rx:-5},{...read,pawR:4,tail:-1,rx:-3},{...read}]);
clip('work',[130,150,120,160,135,150,165,150],[read,{...read,paw:4,lx:-3},{...read,paw:0,lx:-4,pawR:3,rx:-4},
  {...read,paw:-2,pawR:6,rx:-4},{...read,paw:1,pawR:1},{...read,paw:5,pawR:-2,ear:2,tail:-1},{...blink,earR:1},{...read,head:1}]);
clip('watch',[270,185,210,115,150,180,170,195],[{}, {...wide,head:-1},{...wide,lean:-1,tail:2},{...blink,lean:-1},
  {head:1,lean:-1,earR:1},{ear:1,tilt:1},{gaze:2,tilt:1,lean:1},{gaze:1,tail:-1}]);
clip('play',[110,100,120,95,115,90,130,135],[{...crouch},{...lift,...wide},{...lift,paw:10,lx:-7,lean:-1},
  {...lift,paw:6,lx:-8,lean:-1},{...lift,paw:2,lx:-7,...joy},{...crouch,tail:2},{...joy,head:-1},{}]);
clip('stretch',[145,165,210,260,220,165,140,165],[{...blink},{...crouch,...closed},{...stretch,...closed},{...stretch,mouth:'open',face:'closed',tail:2},
  {...stretch,...joy,head:2,tuck:-4},{...crouch,...closed},{head:-2,ear:1,tail:-1,face:'joy'},{}]);
clip('curious',[160,155,240,150,230,175,165],[{ear:1},{...wide,lean:-1,earR:1,tilt:1},{...wide,lean:-1,mouth:'o',tilt:1},
  {...blink},{...wide,lean:2,gaze:3,tilt:-1,tail:2},{lean:1,gaze:2,ear:1,tilt:-1},{}]);
clip('full',[150,175,180,200,150,170,200],[{...closed},{...paws,face:'closed',head:2},{...shy,face:'closed',mouth:'o'},
  {...paws,...joy,head:-1},{...paws,...closed,mouth:'lick'},{...closed,ear:1},{face:'joy'}]);
const nap=[{}, {...blink}, {...closed,ear:1,head:1},{...closed,ear:1,knee:2,head:2,mouth:'open'},{...stretch,...closed,mouth:'o'},z,curl];
clip('nap',[140,130,155,215,175,180,195],nap);
clip('wake',[140,110,130,190,130,110,120,185],[curl,z,{...stretch,...closed},{...crouch,mouth:'open',face:'closed'},
  {...closed,head:-1},{...blink},{head:-1,ear:1},{}]);

require('./exploration.cjs')(clip);
const atlas=new PNG({width:8*192,height:208*Object.keys(clips).length});
const motions={};
for(const [row,[name,frames]] of Object.entries(clips).entries()){
  assert(frames.length<=8);
  motions[name]=frames.map(([ms,opt],col)=>{
    assert(ms>0);
    const {pixels,anchors}=pose(friend?friend.performance(name,col,opt):opt);
    for(const [x,y,c] of pixels)for(let b=0;b<4;b++)for(let a=0;a<4;a++){
      const dx=x*4+a,dy=y*4+b-2;
      assert(dx>=0&&dx<192&&dy>=0&&dy<208);
      c.copy(atlas.data,((row*208+dy)*atlas.width+col*192+dx)*4);
    }
    return [row*8+col,friend?friend.delay(name,col,ms):ms,0,0,0,...anchors];
  });
}
fs.mkdirSync(out,{recursive:true});
fs.writeFileSync(path.join(out,'atlas.png'),PNG.sync.write(atlas));
fs.writeFileSync(path.join(out,'motions.json'),'{\n'+Object.entries(motions).map(([name,frames])=>'  "'+name+'": '+JSON.stringify(frames)).join(',\n')+'\n}\n');
console.log(Object.keys(motions).length,'sequences,',Object.values(motions).flat().length,'frames');
