shader_type canvas_item;
// Sample whole source pixels. Offset increases towards the crown, not the roots.
uniform float clock;
uniform vec2 traveller;
uniform vec2 aki;
uniform vec2 mio;
varying vec2 foot;
varying vec2 local;
void vertex() {
    foot = (MODEL_MATRIX * vec4(32., 72., 0., 1.)).xy;
    local = VERTEX;
}
float push(vec2 body) {
    vec2 d = foot - body;
    return clamp(d.x / 11., -1., 1.) * (1. - smoothstep(12., 40., length(d)));
}
void fragment() {
    float phase = dot(foot, vec2(.015, .006)) - clock * 1.65;
    float gust = .55 + .45 * sin(clock * .49 - foot.x * .008);
    float wind = (sin(phase) + .43 * cos(phase * 1.76 + local.y * .11)) * (1. + gust);
    float height = max(0., 72. - local.y);
    float lean = smoothstep(0., 29., height) * wind;
    if (REGION_RECT.y > 0. || (REGION_RECT.x >= 192. && TEXTURE_PIXEL_SIZE.x > .002)) {
        lean = smoothstep(0., 17., height) * (wind + 5. * (push(traveller) + push(aki) + push(mio)));
    }
    vec2 uv = UV - vec2(round(lean), 0.) * TEXTURE_PIXEL_SIZE;
    vec4 texel = texture(TEXTURE, uv);
    float half_width = TEXTURE_PIXEL_SIZE.x < .002 ? 96. : 32.;
    if (abs(local.x - round(lean) - 32.) > half_width) texel.a = 0.;
    vec2 delta = foot + (local - vec2(32.,72.)) * 2. - traveller;
    if (foot.y > traveller.y && length((delta + vec2(0.,23.)) / vec2(23.,36.)) < 1.
        && mod(floor(local.x)+floor(local.y),2.) < 1.) discard;
    COLOR = texel * vec4(vec3(1. + gust * .075 * smoothstep(8.,52.,height)),1.);
}
