// Shared look for every animated character (hero, enemies), whatever pack it came from:
//  - 1-texel dark outline around the SOLID body only (pack shadows are semi-transparent, so
//    they get no outline)
//  - hit flash towards white that keeps Modulate working (champion/status tints still apply)
//  - per-texel death dissolve with a glowing edge
// Works in the Compatibility renderer (plain canvas_item shader, no screen reads).
shader_type canvas_item;

uniform vec4 outline_color : source_color = vec4(0.06, 0.03, 0.09, 1.0);
uniform float body_alpha = 0.9;               // pixels at least this opaque count as body
uniform float flash : hint_range(0.0, 1.0) = 0.0;
uniform vec4 flash_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform float dissolve : hint_range(0.0, 1.0) = 0.0;
uniform vec4 dissolve_edge_color : source_color = vec4(0.75, 0.45, 1.0, 1.0);

// In fragment(), Godot's COLOR already includes the texture colour, so the node's own colour
// (Modulate x vertex colour) is captured here in vertex(), where COLOR does not include it yet.
varying vec4 node_color;

void vertex() {
    node_color = COLOR;
}

float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}


void fragment() {
    vec4 c = texture(TEXTURE, UV);
    vec2 px = TEXTURE_PIXEL_SIZE;

    // Outline: a non-body pixel (transparent or shadow) touching the body becomes outline
    if (c.a < body_alpha) {
        // Sampled inline: passing the TEXTURE built-in into a helper function makes Godot's shader
        // compiler log a "custom_samplers" error
        // Only this frame's own pixels count: the next frame on the sheet may have art right at its edge
        vec2 first = REGION_RECT.xy;
        vec2 last = REGION_RECT.xy + abs(REGION_RECT.zw); // the size is negative when the sprite is flipped
        float neighbour = max(
            max(UV.x + px.x < last.x ? texture(TEXTURE, UV + vec2(px.x, 0.0)).a : 0.0,
                UV.x - px.x > first.x ? texture(TEXTURE, UV - vec2(px.x, 0.0)).a : 0.0),
            max(UV.y + px.y < last.y ? texture(TEXTURE, UV + vec2(0.0, px.y)).a : 0.0,
                UV.y - px.y > first.y ? texture(TEXTURE, UV - vec2(0.0, px.y)).a : 0.0));
        bool edge = neighbour >= body_alpha;
        if (edge) {
            c = outline_color;
        }
    }

    // Hit flash (only on visible pixels)
    c.rgb = mix(c.rgb, flash_color.rgb, flash * step(0.01, c.a));

    // Dissolve: each texel vanishes at its own random threshold, with a bright rim just before
    if (dissolve > 0.0) {
        float n = hash(floor(UV / px));
        if (n < dissolve) {
            discard;
        }
        if (n < dissolve + 0.08) {
            c.rgb = dissolve_edge_color.rgb;
        }
    }

    // Multiply by the node's colour last, so Modulate tints (champions, poison, frost) keep working
    // (NOT by fragment COLOR: that already contains the texture and would darken the art and
    // erase the outline, which lives on transparent pixels)
    COLOR = c * node_color;
}
