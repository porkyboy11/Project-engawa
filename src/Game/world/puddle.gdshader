shader_type canvas_item;
render_mode unshaded;
uniform sampler2D behind : hint_screen_texture, filter_nearest;
uniform float wet;
uniform float clock;
void fragment(){
    vec2 p=floor(UV*vec2(40.,10.));
    vec2 off=(p-vec2(20.,5.))/vec2(20.,5.);
    float edge=length(off)+sin(p.x*.56+p.y*.92)*.11+sin(p.x*.22)*.14;
    float radius=.52+wet*.43;
    if (edge>radius || wet<.01) discard;
    vec2 uv=SCREEN_UV-vec2(0.,UV.y*66.+1.5*sin(p.y*3.1+clock*3.))*SCREEN_PIXEL_SIZE;
    vec3 col=mix(texture(behind,uv).rgb,vec3(.51,.78,.93),.42);
    float ring=abs(length(off+vec2(.23,.13))-fract(clock*.75)*.65);
    if (edge>radius-.07 || ring<.036) col+=vec3(.21,.19,.13);
    COLOR=vec4(col,wet*.84);
}
