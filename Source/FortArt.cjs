// Nightwatch's original defense sprites. Run Artwork.cjs --fortress for this set.
module.exports=({sprite,row,box,dot,line,fill,ink,grey,dk,silver,teak,oak,sand,orange,teal,plate,bolts})=>{
  const stakes=box(7,64,86,17,teak)+box(13,52,12,39,oak)+box(75,52,12,39,oak)
    +line('M31 70H68',oak,3)+dot(18,72,3,silver,2)+dot(81,72,3,silver,2);
  const rope=p=>line(p,ink,10)+line(p,'#efc27c',5);
  sprite('Snare',stakes+rope('M44 68C10 61 14 12 48 12C87 10 92 61 53 68L69 85')+box(41,62,15,11,grey));
  sprite('Spent',stakes+rope('M24 71L42 64Q40 36 59 47Q78 56 50 69L69 83')+box(41,62,15,11,grey));
  const base=box(4,34,92,58,dk,5)+box(8,40,84,31,grey)+box(10,76,80,10,ink,0)
   +row(5,i=>line('M'+(15+16*i)+' 83l6 -5',sand,4))+row(4,i=>box(11+21*i,47,15,13,ink,4,2));
  sprite('Retractable',base+row(4,i=>dot(18+21*i,53,4,silver,2)));
  sprite('Raised',base+row(4,i=>fill('M'+(10+21*i)+' 55l8 -46l9 46Z',silver,3)
    +line('M'+(18+21*i)+' 28v23',grey,2))+box(8,65,84,6,orange,1,2));
  sprite('Shutter',box(1,0,98,100,dk,0)+row(5,i=>box(7,5+i*18,86,17,grey,1,3)
    +line('M11 '+(9+i*18)+'h78',silver,2))+box(4,37,92,25,ink)
    +row(5,i=>line('M'+(10+17*i)+' 56l9 -13',sand,7))+line('M50 3V97',ink,4));
  sprite('Brace',plate+bolts+fill('M8 71L81 9L92 22L18 85Z',sand)+dot(26,67,4,grey)+dot(74,26,4,grey));
  sprite('Motor',box(5,32,90,39,grey)+box(20,16,60,68,dk,8)+row(4,i=>box(28+i*12,26,8,48,silver,2,2))+
    box(36,40,28,20,orange)+line('M44 50h12',sand,3));
  sprite('Console',box(6,33,88,59,dk,6)+box(10,61,80,26,grey,3)+box(10,8,80,55,grey,5)+box(15,13,70,44,'#112c32',2)
    +line('M21 36H79M50 18V52','#27525b',2)+dot(50,35,16,'none',2).replace('fill=', 'stroke="#437977" fill=')
    +line('M50 35L64 22',teal,3)+line('M26 25h10v18h12',teal,3)+dot(58,39,3,sand,1)
    +row(3,i=>line('M20 '+(68+i*5)+'h34',dk,3))+dot(67,74,5,teal,2)+dot(81,74,5,orange,2));
};
