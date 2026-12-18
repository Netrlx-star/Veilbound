// Full-screen colour grade + vignette for the game world (placed on a CanvasLayer between the
// world and the HUD, so menus and the HUD are never graded). Pulls every asset pack towards one
// gothic palette: slightly desaturated, a bit more contrast, cool violet shadows, warm highlights.
// Compatibility-safe: one screen read, no HDR.
shader_type canvas_item;

uniform sampler2D screen_tex : hint_screen_texture, filter_nearest;
uniform float saturation : hint_range(0.0, 2.0) = 0.86;
uniform float contrast : hint_range(0.5, 2.0) = 1.08;
uniform vec4 shadow_tint : source_color = vec4(0.86, 0.84, 1.06, 1.0);
uniform vec4 highlight_tint : source_color = vec4(1.06, 1.00, 0.90, 1.0);
uniform float vignette_strength : hint_range(0.0, 1.0) = 0.42;
uniform float vignette_inner : hint_range(0.0, 1.0) = 0.38;
uniform float vignette_outer : hint_range(0.0, 1.5) = 0.86;

void fragment() {
    vec3 c = texture(screen_tex, SCREEN_UV).rgb;

    float luma = dot(c, vec3(0.299, 0.587, 0.114));
    c = mix(vec3(luma), c, saturation);              // gentle desaturation
    c = (c - 0.5) * contrast + 0.5;                   // a touch more contrast

    // Split toning: shadows lean cool/violet, highlights lean warm
    c *= mix(shadow_tint.rgb, highlight_tint.rgb, clamp(luma * 1.4, 0.0, 1.0));

    // Soft oval vignette
    vec2 d = (SCREEN_UV - 0.5) * vec2(1.0, 0.85);
    float v = smoothstep(vignette_inner, vignette_outer, length(d) * 1.4142);
    c *= 1.0 - v * vignette_strength;

    COLOR = vec4(clamp(c, 0.0, 1.0), 1.0);
}
