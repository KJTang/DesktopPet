// Original pixel characters built on the same attachment points as Mochi.
// Each part is drawn in the current pose. The atlas has no runtime dependencies.
module.exports=function character(id){
  const dragon=id==='sprig';
  const palette=dragon?{
    k:'163d46',b:'285d63',o:'318a87',g:'5ed1a1',h:'b1f2b6',
    a:'3ba291',s:'87dfac',w:'c4f3c1',i:'112f43',p:'ffa580',r:'db6b56',
    y:'ffd86c',v:'157477',z:'ffe6a1',f:'ffecc0',n:'fa9f47'
  }:{
    k:'463258',b:'725585',o:'a280c7',g:'cba6ea',h:'edd6ff',
    a:'ae86c9',s:'d7baef',w:'fff5e8',i:'34204c',p:'ff9da7',r:'d85576',
    y:'ffdd80',v:'ac386b',z:'ffd3cb',f:'fe879c',n:'ffc05d'
  };
  function performance(name,col,pose){
    const step=col===7&&['sit_down','stand_up'].includes(name)?0:[0,1,2,1,0,-1,-2,-1][col];
    const shift=dragon?Math.sign(step):0;
    const p={...pose,step};
    if(dragon){
      if(!p.rig)p.tail=Math.max(-3,Math.min(3,(p.tail||0)+shift));
      p.flap=['jump','fall','drag','run','wall_jump','play'].includes(name);
    }else{
      p.flutter=['jump','run','drag','fall','wall_jump','wave'].includes(name);
      if(name==='run'&&!p.rig){
        // Bunny hop: both feet leave the ground at once, ears lag by one frame.
        p.lift=p.liftR=[0,1,2,2,1,0,0,0][col];
        p.foot=p.footR=[1,0,-1,-3,-2,0,1,1][col];
      }
    }
    return p;
  }
  function delay(name,col,ms){
    const pace=dragon?{idle:1.17,climb:.86,play:1.08,watch:1.3}:
      {idle:.96,run:.86,pet:1.18,climb:1.17,study:1.16,stretch:1.18};
    return Math.round(ms*(pace[name]||1));
  }
  function tail(p,trail){
    const {stroke,oval,shade,paint,px,opt}=p;
    const [x,y]=trail[0];
    if(!dragon){
      const tx=x+7,ty=trail.at(-1)[1]>=44?44:Math.min(44,y-1+Math.sign(opt.step));
      oval(tx,ty,5,4,'s');oval(tx+2,ty-2,3,3,'w');oval(tx-1,ty-3,3,3,'w');
      oval(tx-3,ty,3,3,'w');oval(tx+1,ty+1,3,2,'w');
      px(tx+4,ty,'h');paint();
      return [tx,ty];
    }
    const [tx,ty]=trail.at(-1);
    for(let j=1;j<trail.length;j++)stroke('o',j===1?3:2,...trail[j-1],...trail[j]);
    shade();
    for(let j=1;j<trail.length;j++)stroke('g',j===1?2:1,...trail[j-1],...trail[j]);
    paint();
    // The leaf at the tip folds back in the wind.
    const bend=Math.min(42-tx,opt.step);
    stroke('o',1,tx,ty,tx-1,ty-4,tx-3,ty-6);
    stroke('g',1,tx,ty-1,tx+2,ty-4,tx+2+bend,ty-7);
    stroke('h',0,tx,ty,tx+1,ty-4);px(tx-2,ty-5,'w');paint();
    return [tx,ty];
  }
  function back(p,x,y){
    const {stroke,oval,paint,opt}=p;
    if(!dragon)return;
    const beat=opt.flap?opt.step:Math.sign(opt.step);
    const bx=x+7,by=y-4,tip=Math.min(44,bx+9);
    // Fan-like leaf wing and amber veins.
    stroke('o',2,bx,by,tip-3,by-3-beat);
    stroke('g',1,bx,by,tip-1,by-6-beat);
    stroke('g',1,bx,by+2,tip,by+1-beat);
    stroke('h',0,bx,by,tip-1,by-6-beat);
    stroke('y',0,bx+1,by+1,tip-2,by-2-beat);paint();
    oval(x+4,y+2,1,1,'y');paint(null);
  }
  function head(p,[bx,by]){
    const {px,box,oval,stroke,shade,paint,X,Y,tilt,face,mouth,gaze,sway,ear,earR,opt}=p;
    // Sprig's golden neck cloth / Taro's rose bow.
    stroke(dragon?'n':'v',2,bx-6,by-2,bx+1,by-1,bx+8,by-3);
    stroke(dragon?'y':'p',1,bx-6,by-2,bx,by-2,bx+7,by-3);
    if(dragon)stroke('n',1,bx+5,by-1,bx+8,by+2,bx+7,by+4);
    else {oval(bx+5,by,3,2,'f');oval(bx,by,3,2,'f');oval(bx+2,by,1,1,'y')}
    paint();
    if(dragon){
      for(const f of [-1,1]){
        const ax=X+7*f,ay=Y-7+f*tilt,tx=ax+4+opt.step;
        const top=Math.max(3,ay-9+(f===1?earR:ear));
        stroke('n',2,ax,ay,ax+2,top+3);stroke('y',1,ax,ay-1,ax+2,top+2,tx,top);
        stroke('f',0,tx,top,ax+2,top+2);paint();
      }
      // A leafy crest with three individually shaded tips.
      const rx=X+10;
      for(let j=0;j<3;j++){
        const ex=Math.min(44,rx+5+j%2),ey=Y-9+5*j+Math.sign(opt.step);
        stroke('o',2,rx,Y-4+j*3,ex-2,ey+1);
        stroke('g',1,rx,Y-5+j*3,ex,ey);
        px(ex,ey,'h');paint();
      }
      oval(X,Y,12,11,'o');oval(X-1,Y-1,12,10,'g');
      oval(X-3,Y+4,11,6,'g');oval(X-5,Y+5,9,5,'z');paint();
      stroke('h',0,X-8,Y-7,X-5,Y-9,X,Y-9);
      box(X-2,Y-8,2,2,'h');px(X+1,Y-6,'w');px(X+6,Y-6,'w');paint(null);
    }else{
      for(const f of [-1,1]){
        const ex=X+f*7;
        const curl=f===1?earR:ear;
        const top=Math.max(5,Y-14+curl+(opt.flutter?opt.step*f:0));
        const outer=Math.min(42,Math.max(7,ex+f*(2+curl)+Math.sign(opt.step)));
        const ey=Y-6;
        stroke('o',4,ex,ey,outer,top+2);stroke('g',3,ex,ey-1,outer,top);
        stroke('p',2,ex,ey,outer,top+2);stroke('z',1,ex,ey,outer,top+2);
        paint();
      }
      oval(X,Y,13,11,'s');oval(X,Y-1,13,10,'g');
      oval(X,Y+4,13,6,'s');shade();
      oval(X-3,Y+5,10,6,'w');oval(X-3,Y-4,3,7,'h');
      oval(X-4,Y-8,3,3,'g');paint();
      // Floppy ear tips curl over the sides of the face.
      for(const f of [-1,1]){
        const tx=Math.max(5,Math.min(42,X+13*f+(opt.flutter?opt.step:0)));
        const drop=(f===1?earR:ear)+Math.sign(opt.step)*f;
        const ey=Y-2+drop;
        stroke('o',3,X+10*f,Y-8,tx,Y-4,tx,ey+2);
        stroke('g',2,X+10*f,Y-9,tx,Y-5,tx,ey+1);
        stroke('h',0,tx+f,Y-5,tx+f,ey+1);paint();
      }
      const fx=X+9,fy=Y-7+tilt;
      for(const [dx,dy] of [[0,-2],[-2,0],[2,0],[0,2]])oval(fx+dx,fy+dy,1,1,'w');
      oval(fx,fy,1,1,'n');px(fx,fy,'y');paint();
    }
    const mx=X-3+gaze,my=Y+5+sway;
    for(const f of [-1,1]){
      let ex=Math.max(X-9,Math.min(X+8,mx+f*6)),ey=Y+sway+tilt*f;
      const closed=face==='closed'||face==='joy';
      if(closed){
        let c=face==='joy'?-1:1;
        stroke('k',0,ex-2,ey+1,ex-1,ey+1+c,ex+1,ey+1+c,ex+2,ey+1);
      }else if(face==='blink')box(ex-2,ey,5,1,'i');
      else if(face==='squint')stroke('i',0,ex+f,ey-2,ex-f,ey,ex+f,ey+2);
      else{
        oval(ex,ey,face==='wide'?3:2,3,'i');
        box(ex-1,ey-2,2,2,'u');box(ex,ey+1,2,1,dragon?'t':'v');px(ex+1,ey+2,dragon?'l':'f');
      }
      box(ex-1+f,ey+4,3,1,'p');px(ex+f,ey+5,'p');
    }
    if(dragon){
      px(mx-2,my-2,'b');px(mx+2,my-2,'b');
      if(mouth==='smile'){px(mx-2,my+1,'u');px(mx+2,my+1,'u')}
    }else{
      box(mx-1,my-2,3,1,'r');px(mx,my-1,'r');
    }
    if(mouth==='open'||mouth==='lick'||mouth==='o'){
      oval(mx,my+1,mouth==='o'?1:2,2,'k');box(mx-1,my+1,3,1,'r');
      if(mouth==='lick')oval(mx,my+3,1,1,'p');
    }else{
      box(mx-1,my+1,3,1,'k');
      px(mx-2,my,'k');px(mx+2,my,'k');
      if(!dragon)px(mx,my,'k');
    }
    paint(null);return [mx,my];
  }
  return {palette,head,back,tail,performance,delay};
};
