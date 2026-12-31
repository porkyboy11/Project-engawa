shader_type canvas_item;
render_mode unshaded;
uniform float clock;
uniform float mist;
uniform float rain;
uniform float amber;
uniform vec2 corner;
uniform float zoom;
float hash(vec2 p) { return fract(sin(dot(p,vec2(71.37, 17.19)))*1543.31); }
float haze(vec2 p){
    vec2 i=floor(p), f=smoothstep(vec2(0.),vec2(1.),fract(p));
    return mix(mix(hash(i),hash(i+vec2(1.,0.)),f.x), mix(hash(i+vec2(0.,1.)),hash(i+vec2(1.)),f.x),f.y);
}
void fragment(){
    vec2 p=corner+UV*vec2(960.,540.)/zoom;
    float t=clock;
    float fog=haze(p/vec2(230.,100.)-vec2(t*.074,0.));
    fog=.74*fog+.26*haze(p/vec2(95.,47.)-vec2(t*.14,t*.04));
    float light=amber*pow(.5+.5*sin(p.x*.027-p.y*.043+fog*4.),5.);
    vec2 q=vec2(p.x+p.y*.21,p.y-t*485.);
    vec2 cell=floor(q/vec2(29.,58.));
    vec2 drop=mod(q,vec2(29.,58.));
    float streak=rain*step(abs(drop.x-28.*hash(cell)),.67)*step(drop.y,11.)*step(.32,hash(cell+3.));
    float motes=step(.938,hash(floor(p/73.))) * step(length(mod(p,73.)-vec2(36.+sin(t*.84+p.y*.015)*23.,36.+sin(t*.59+p.x*.003)*27.)),1.5);
    float gold=light*.14+motes*.8*(1.-rain);
    float opacity=mist*smoothstep(.23,.9,fog)*.42+streak*.47;
    COLOR=vec4(mix(vec3(.90,.94,1.),vec3(1.,.79,.34),gold/(gold+opacity+.001)),min(.75,opacity+gold));
}
