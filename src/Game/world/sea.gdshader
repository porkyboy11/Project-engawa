shader_type canvas_item;
uniform float clock;
varying vec2 point;
void vertex(){point=(MODEL_MATRIX*vec4(VERTEX,0.,1.)).xy;}
void fragment(){
    vec2 p=floor(point/2.);
    float tide=sin(p.y*1.21+clock*1.6+sin(p.x*.15-clock)*.8);
    float fleck=sin(p.x*.23+clock+p.y*3.)*.5+sin(p.x*.12-clock*.7)*.5;
    COLOR.rgb+=vec3(.03,.055,.05)*tide+vec3(.38,.32,.23)*step(1.65,tide+fleck);
}
