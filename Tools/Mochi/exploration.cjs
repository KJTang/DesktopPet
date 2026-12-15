// Drawn in 48×52 design pixels. A paw centred at (10,18) touches the wall
// at x=6 and therefore the window corner at (24,70) on the published sheet.
module.exports=function exploration(clip){
  const arm=(...path)=>({path}), leg=(...path)=>({path,leg:true});
  const pads=limb=>({...limb,pad:true});
  const eyes={face:'wide'},oops={...eyes,mouth:'o'},smile={face:'joy'},blink={face:'blink'};
  const squeeze={face:'squint',ear:2};
  // Each paw has a separate flight and load phase. The far forearm is
  // beneath the head, the near one folds round the visible side of the chest.
  function wall({hx=25,hy=22,cx=26,cy=37,a=[10,18],b=[10,28],f=[10,39],r=[16,45],
                 tip=[40,28],spread=0,fold=0,...face}={}){
    const trail=[[cx+4,cy+3],[36,cy+4],[41,cy+2],[42,tip[1]<cy?cy-3:cy+4],tip];
    const far={...arm(cx-6,cy-6,13+spread,Math.max(a[1]+3,hy+4),...a),reach:true};
    const elbowY=Math.max(hy+9,cy-3-fold);
    const near={...arm(cx-3,cy-2,16+spread,elbowY,11+spread,elbowY-4,b[0],b[1]+3,...b),reach:true};
    return {sway:-1,ear:1,gaze:1,...face,rig:{
      head:[hx,hy],body:[cx,cy,10,8],collar:[hx,hy+12],tail:trail,
      back:[far,leg(cx-6,cy+1,15,cy+1,...f)],
      middle:[leg(cx+4,cy+1,cx-1,cy+4-fold,...r)],
      front:[near]
    }};
  }
  const start={a:[10,18],b:[10,28],f:[10,38],r:[16,45]};
  clip('wall_grab',[60,65,75,85,90,110],[
    wall({...start,hx:28,hy:21,cx:29,cy:36,b:[18,29],f:[15,40],r:[25,45],tip:[41,24],...eyes}),
    wall({...start,hx:26,hy:20,cx:28,b:[14,26],r:[22,44],tip:[42,26],...oops}),
    wall({...start,hx:24,hy:21,cx:25,b:[10,25],tip:[42,28],...blink}),
    wall({...start,hx:23,hy:24,cx:24,cy:39,b:[10,27],tip:[40,32],...squeeze}),
    wall({...start,hx:24,hy:23,cy:38,tip:[39,31]}),wall(start)
  ]);
  clip('climb',[95,85,85,95,95,85,85,95],[
    wall(start),
    wall({hx:24,hy:21,cy:36,a:[10,20],b:[13,26],f:[10,40],r:[17,42],tip:[42,27]}),
    wall({hx:24,hy:20,cx:25,cy:35,a:[10,22],b:[12,20],f:[10,42],r:[14,39],tip:[42,26],fold:2,earR:2}),
    wall({hx:25,hy:21,cy:36,a:[10,24],b:[10,15],f:[10,44],r:[10,36],tip:[40,26],fold:2}),
    wall({hx:26,hy:22,a:[10,27],b:[10,18],f:[12,45],r:[10,38],tip:[39,28]}),
    wall({hx:25,hy:21,cy:36,a:[13,26],b:[10,20],f:[15,42],r:[10,40],tip:[38,29]}),
    wall({hx:24,hy:20,cx:25,cy:35,a:[12,21],b:[10,23],f:[14,39],r:[10,42],tip:[39,30],ear:2}),
    wall({hx:24,hy:21,cy:36,a:[10,15],b:[10,26],f:[10,36],r:[10,44],tip:[40,29]})
  ]);
  clip('climb_look',[125,100,170,220,180,190,100,135],[
    wall(start),wall({...blink,hy:23}),wall({gaze:2,tilt:-1,hx:26,tip:[39,27]}),
    wall({gaze:5,tilt:-1,hx:28,earR:0,tip:[38,26],...eyes}),
    wall({gaze:6,hx:28,hy:23,sway:0,b:[10,29],tip:[37,27],...oops}),
    wall({gaze:5,hx:27,earR:3,tip:[38,28]}),wall({gaze:2,hx:26,...blink}),wall(start)
  ]);
  clip('wall_slide',[90,100,110,100,95,85],[
    wall({...eyes,a:[10,14],b:[10,22],f:[10,37],r:[13,43]}),
    wall({hy:23,cy:38,a:[10,13],b:[10,19],r:[17,44],tip:[38,24],...oops}),
    wall({hy:24,cy:39,a:[10,12],b:[10,16],r:[20,45],tip:[38,21],...squeeze}),
    wall({hy:25,cy:40,a:[10,12],b:[10,18],r:[18,44],tip:[39,19],...squeeze}),
    wall({hy:24,cy:39,a:[10,14],b:[10,21],r:[15,44],tip:[41,22],...blink}),
    wall({hy:23,cy:38,a:[10,15],b:[10,23],r:[14,43],tip:[42,25],...eyes})
  ]);
  clip('wall_jump',[80,95,70,85,90,115,120],[
    wall(),wall({hx:23,hy:23,cx:23,cy:38,a:[10,22],r:[10,42],tip:[37,30],...squeeze}),
    wall({hx:23,hy:21,cx:23,cy:36,a:[10,23],r:[10,43],tip:[39,24],...blink}),
    wall({hx:26,hy:19,cx:26,cy:35,a:[13,21],b:[13,29],f:[10,42],r:[10,45],tip:[42,26],...eyes}),
    wall({hx:28,hy:19,cx:29,cy:35,a:[16,22],b:[16,33],f:[10,45],r:[16,44],tip:[42,29],gaze:3,...oops}),
    wall({hx:28,hy:20,cx:29,cy:35,a:[18,28],b:[18,35],f:[14,44],r:[22,45],tip:[42,30],gaze:4,...eyes}),
    {...eyes,air:true,x:1,lean:2,tail:-2,paw:6,pawR:6,lx:-4,rx:5,gaze:5,ear:1}
  ]);
  // Fixed outside corner. The second paw comes on and off the rim.
  const suspended={hx:26,hy:26,cy:40,cx:27,a:[12,14],b:[10,18],f:[17,44],r:[24,45],tip:[41,35]};
  const hang=p=>wall({...suspended,...p});
  clip('hang',[115,125,140,155,135,130,155,145],[
    hang(),hang({hy:27,cx:28,f:[18,45],r:[26,44],tip:[41,32]}),
    hang({hy:28,hx:27,cx:29,f:[19,45],r:[29,43],tip:[42,30],...oops}),
    hang({hy:27,hx:27,cx:28,f:[18,44],r:[27,44],tip:[42,31],...blink}),
    hang({hy:26,cx:26,f:[15,42],r:[22,45],tip:[42,34]}),
    hang({hy:25,hx:25,cx:25,a:[10,21],f:[13,42],r:[20,45],tip:[40,38]}),
    hang({hy:25,hx:25,cx:25,a:[13,22],f:[13,43],r:[19,45],tip:[39,37],ear:2}),
    hang({hy:26,a:[11,20],f:[15,44],r:[21,45],tip:[40,36]})
  ]);
  const peek={hx:23,hy:17,cx:24,cy:34,ear:2,fold:2,f:[12,42],r:[18,45],tip:[42,27],...eyes};
  clip('peek',[100,100,110,130,190,190,140,150],[
    hang(),hang({hy:24,cy:39,cx:26,...blink}),
    hang({hx:25,hy:21,cy:37,cx:25,f:[15,42],r:[22,45]}),
    hang({hx:24,hy:19,cx:24,cy:35,f:[13,42],r:[19,45],tip:[41,30]}),
    hang(peek),hang({...peek,tilt:1,gaze:1,tip:[40,26],mouth:'o'}),
    hang({...peek,earR:3,...blink}),hang({...peek,tip:[41,28]})
  ]);
  clip('pull_up',[85,85,90,100,105,90,90,110],[
    hang(),hang({hx:25,hy:23,cx:26,cy:38,f:[15,42],r:[21,43],...squeeze}),
    hang({hx:24,hy:20,cx:24,cy:35,f:[13,39],r:[17,41],tip:[42,32],fold:2,...squeeze}),
    hang({...peek,f:[10,35],r:[13,40],...squeeze}),
    hang({...peek,hx:23,hy:18,a:[10,20],b:[11,23],f:[11,35],r:[16,40],fold:4,tip:[39,24],...blink}),
    wall({hx:23,hy:22,cx:23,cy:36,a:[10,30],b:[13,34],f:[13,40],r:[19,43],fold:2,tip:[40,21]}),
    {knee:3,head:2,paw:-3,lx:-4,ear:1,...blink},{...smile}
  ]);
  // Seat contact is the middle of the hip at y=42. The legs swing in
  // counterphase, with paw pads visible on the forward kick.
  function seat({shift=0,nod=0,swing=0,tip=[40,46],hold=0,hip=42,ankle=46,...face}={}){
    const cy=hip-8,hx=22+shift,hy=cy-16+nod;
    const left=leg(18,cy+4,17,hip,16+swing,ankle-Math.max(0,-swing));
    const right=leg(28,cy+3,28,hip,28-swing,ankle-Math.max(0,swing));
    const path=[[29,cy+1],[35,cy+1],[39,cy+3],[41,Math.min(cy+6,43)],tip];
    return {ear:2,...face,rig:{
      head:[hx,hy],body:[24,cy,12,7],collar:[hx,cy-4],tail:path,
      back:[],middle:[swing<-1?pads(left):left,swing>1?pads(right):right],
      front:[arm(hx-6,cy-3,16,cy+2,18+hold,cy+3),arm(hx+6,cy-3,29,cy+1,27-hold,cy+3)]
    }};
  }
  const settled=seat();
  clip('sit_down',[100,100,120,120,100,90,85,140],[
    {},{knee:2,ear:1,lean:1,lx:-2,rx:2},{knee:3,ear:2,lean:2,lx:-3,rx:3,...blink},
    seat({hip:47,ankle:45,nod:2,tip:[40,32],hold:-3,...blink}),
    seat({hip:45,ankle:45,nod:1,tip:[42,38],hold:-2}),
    seat({hip:43,ankle:45,nod:1,tip:[42,42]}),
    seat({nod:1,tip:[41,45],...smile}),settled
  ]);
  clip('sit_idle',[185,170,210,180,170,165,210,170],[
    settled,seat({swing:-2,tip:[39,46],hold:1}),
    seat({swing:-4,tip:[36,44],nod:-1,hold:1,earR:1}),seat({swing:-2,tip:[36,45],nod:-1,...blink}),
    seat({tip:[38,46],...smile}),seat({swing:2,tip:[41,46],hold:1}),
    seat({swing:4,tip:[42,44],nod:1,hold:1,tilt:1}),seat({swing:2,tip:[42,45],nod:1})
  ]);
  clip('stand_up',[125,115,105,95,110,105,100,110],[
    settled,seat({nod:1,shift:-1,hold:-2,...blink}),
    seat({hip:43,nod:2,shift:-2,hold:-4,tip:[42,42],...squeeze}),
    seat({hip:45,ankle:44,shift:-2,hold:-4,nod:2,tip:[42,37],...squeeze}),
    seat({hip:47,ankle:45,shift:-2,hold:-2,nod:1,tip:[40,31]}),
    {knee:2,ear:1,paw:-3,pawR:-3},{head:-1,earR:1,...smile},{}
  ]);
  clip('ledge_look',[120,140,155,165,220,180,145,130],[
    {},{lean:-1,knee:1,sway:1},{lean:-2,knee:3,head:2,sway:1,lx:-4,ear:1},
    {lean:-2,knee:4,head:4,sway:1,lx:-5,paw:-5,ear:2,tail:0,...eyes},
    {lean:-2,knee:4,head:5,sway:2,lx:-6,paw:-5,tilt:-1,ear:2,tuck:-4,...oops},
    {lean:-2,knee:4,head:4,sway:1,lx:-5,paw:-5,ear:2,tail:-1,...blink},
    {lean:-1,knee:2,sway:1,ear:1},{gaze:2,earR:1}
  ]);
  clip('balance',[90,100,125,95,120,125,110,110],[
    {lean:1,knee:1,...eyes},{lean:3,knee:1,lx:-6,rx:5,paw:5,pawR:1,tail:-3,tilt:1,...oops},
    {lean:5,tilt:1,lx:-7,rx:6,paw:10,pawR:3,front:true,tail:-5,tuck:3,lift:3,...oops},
    {lean:1,lx:-5,rx:5,paw:4,pawR:5,...blink},
    {lean:-2,lx:-5,rx:7,paw:2,pawR:9,rightFront:true,tail:0,liftR:3,tilt:-1,...eyes},
    {lean:-1,lx:-3,rx:5,paw:3,pawR:5,tail:-1},{knee:1,...blink},{}
  ]);
  clip('surprise_fall',[80,80,85,100,95,115],[
    {lean:-1,sway:1,...eyes},{lean:-2,ear:2,paw:7,lx:-4,front:true,...oops},
    {front:true,rightFront:true,paw:13,pawR:8,lx:-6,rx:6,ear:2,tail:-3,...oops},
    {front:true,rightFront:true,paw:15,pawR:12,lx:-7,rx:7,ear:2,foot:-4,footR:2,tuck:-4,...squeeze},
    {front:true,rightFront:true,paw:10,pawR:14,lx:-5,rx:6,footR:3,tail:-1,...oops},
    {air:true,front:true,rightFront:true,paw:7,pawR:7,lx:-4,rx:6,ear:1,...oops}
  ]);
};
