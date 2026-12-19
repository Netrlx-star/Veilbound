// Drifting pixel fog for menu backdrops (UI.MenuBackdrop): three layers of scrolling noise moving
// at different speeds and directions, thicker towards the bottom, quantised to a 320x180 grid and a
// handful of soft alpha steps so it reads as pixel-art mist at 4x. Compatibility-safe.
shader_type canvas_item;

uniform sampler2D noise_tex : repeat_enable, filter_linear;
uniform vec4 fog_color : source_color = vec4(0.55, 0.50, 0.72, 1.0);
uniform float speed = 0.010;
uniform float density = 0.40;
uniform float height = 0.60;           // fraction of the screen (from the bottom) the fog fills
uniform vec2 pixel_grid = vec2(320.0, 180.0);

void fragment() {
    vec2 uv = floor(UV * pixel_grid) / pixel_grid;
    float n1 = texture(noise_tex, vec2(uv.x * 1.6 + TIME * speed, uv.y * 1.1)).r;
    float n2 = texture(noise_tex, vec2(uv.x * 2.7 - TIME * speed * 1.7, uv.y * 1.9 + 0.37)).r;
    float n3 = texture(noise_tex, vec2(uv.x * 4.3 + TIME * speed * 0.6, uv.y * 3.1 + 0.71)).r;
    float n = n1 * 0.45 + n2 * 0.35 + n3 * 0.20;
    float mask = smoothstep(1.0 - height, 1.0, uv.y);
    float a = smoothstep(0.42, 0.78, n) * mask * density;
    a = floor(a * 10.0) / 10.0;        // soft alpha steps: wispy, banded pixel mist
    COLOR = vec4(fog_color.rgb, a);
}
