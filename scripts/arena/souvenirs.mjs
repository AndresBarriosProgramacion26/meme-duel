// Original episode emblems drawn as paths at 100 units. The dark shadow is
// part of the outline, so each sticker also reads against the neon board.
export function souvenirs({ink, white, mint, pink, gold, blue, svg, crest}) {
  const accent = '#81b7ff';
  const path = (d,c=white,line=ink,w=4)=>
    '<path d="'+d+'" fill="'+c+'" stroke="'+line+'" stroke-width="'+w+'"/>';
  const open = (d,c=white,w=5)=>path(d,'none',c,w);
  const dot = (x,y,r,c=ink)=>'<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="'+c+'"/>';
  const star=(x,y,r,c=white)=>'<g transform="translate('+x+' '+y+') scale('+r/10+')">'+
    path('M0 -11Q1 -2 10 0Q1 2 0 11Q-1 2 -10 0Q-1 -2 0 -11Z',c,'none',0)+'</g>';
  const art = [
    ['Vé vòng trong', '<g transform="rotate(-15 50 50)">'+
      path('M12 22H88V41C75 42 75 58 88 59V78H12V59C25 58 25 42 12 41Z',gold)+
      open('M63 23v9m0 13v10m0 13v9',ink,4)+
      '<g transform="translate(40 50) scale(.36)">'+crest(ink,mint,white)+'</g>'+
      open('M71 32H80M71 68H80',pink,4)+'</g>'],
    ['Bản đồ đường đua',path('M9 25 36 13 62 25 90 14V72L62 85 36 72 9 85Z',mint)+
      path('M36 13 62 25V85L36 72Z',white)+
      open('M18 64C27 30 41 72 55 49L71 33',blue,6)+
      dot(19,63,5)+path('M72 54C55 35 54 23 71 20C89 21 89 38 72 54Z',pink)+dot(72,32,5,white)],
    ['Hộp bánh',path('M16 40H84L81 79H19Z',gold)+
      path('M9 33H91V51H9Z',pink)+path('M43 32H57V79H43Z',mint)+
      path('M50 31C22 -2 10 27 27 32ZM50 31C78 -2 90 27 73 32Z',mint)+
      dot(50,31,7,white)+open('M23 60H34M68 69H75',ink,3)],
    ['Nến số 1',path('M53 7Q70 24 56 32Q35 36 40 20L46 22Z',gold)+
      path('M26 49 48 35H64V68H78V84H24V68H42V55L33 60Z',pink)+
      open('M35 48 49 40H56V55',white,4)+
      path('M13 22 29 28 18 35Z',mint,ink,3)+star(79,37,12,gold)],
    ['Một đường truyền riêng',open('M12 35Q50 4 88 35',ink,18)+open('M12 33Q50 2 88 33',mint,11)+
      open('M27 53Q50 34 73 53',ink,18)+open('M27 51Q50 32 73 51',accent,10)+
      '<g transform="translate(50 74) scale(.35)">'+crest(gold)+'</g>'],
    ['Chìa khóa phòng thật',path('M46 42 17 71V84H32L38 78V69H48V59H57L63 53Z',gold)+
      path('M62 10 89 37 62 64 35 37Z',mint)+
      path('M62 25 74 37 62 49 50 37Z',ink)+
      dot(62,35,4,white)+open('M28 72 42 58',white,3)+star(84,13,8,gold)],
    ['Quyền vào chung kết',open('M31 23H12Q10 53 39 53M69 23H88Q90 53 61 53',ink,12)+
      open('M31 23H12Q10 53 39 53M69 23H88Q90 53 61 53',gold,5)+
      path('M25 14H75Q76 55 57 58V70H71V82H29V70H43V58Q24 55 25 14Z',gold)+
      '<g transform="translate(50 35) scale(.34)">'+crest(ink,white)+'</g>'+
      open('M34 74H66',pink,4)],
    ['Một khách đi cùng',path('M18 66V27Q18 13 31 13H55Q68 13 68 27V60H82V74H74V87H62V74H33V87H21V74H13V60H18Z',mint)+
      path('M13 60Q32 45 80 60V74H13Z',accent)+
      path('M66 15H78V27H90V39H78V51H66V39H54V27H66Z',gold)+
      dot(32,33,4)+dot(45,33,4)+open('M31 44Q39 51 47 44',ink,3)]
  ];
  return Object.fromEntries(art.map(([name,s],index)=>{
    const id='award-'+(index+1);
    const shape='<g stroke-linecap="round" stroke-linejoin="round">'+s+'</g>';
    const layer='<defs><filter id="edge" x="-30%" y="-30%" width="160%" height="160%">'+
      '<feMorphology in="SourceAlpha" operator="dilate" radius="3.25" result="expanded"/>'+
      '<feOffset in="expanded" dy="3" result="shade"/>'+
      '<feFlood flood-color="'+ink+'" result="dark"/>'+
      '<feComposite in="dark" in2="shade" operator="in" result="shadow"/>'+
      '<feFlood flood-color="'+white+'" result="paper"/>'+
      '<feComposite in="paper" in2="expanded" operator="in" result="border"/>'+
      '<feMerge><feMergeNode in="shadow"/><feMergeNode in="border"/><feMergeNode in="SourceGraphic"/></feMerge></filter></defs>';
    return [id,svg(108,108,layer+'<g transform="translate(4 4)" filter="url(#edge)">'+shape+'</g>',name)];
  }));
}
