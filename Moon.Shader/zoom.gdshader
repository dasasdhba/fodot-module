// fragment zoom
// this can be used for camera scaling
// (especially for pixel art games)

shader_type canvas_item;

instance uniform vec2 zoom = vec2(1.0);
instance uniform vec2 zoom_pivot = vec2(0.5);

varying vec4 modulate;

void vertex() {
	modulate = COLOR;
}

void fragment() {
	vec2 d = UV - zoom_pivot;
    vec2 uv = zoom_pivot + d / zoom;
	vec4 color = texture(TEXTURE, uv);
	COLOR = color * modulate;
}
