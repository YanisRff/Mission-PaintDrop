shader_type canvas_item;
// Tableau qui se peint : passe du sprite "avant" (celui du Sprite2D) au sprite "après"
// (finished_texture) par des coups de pinceau successifs, en aller-retour.
// Les deux images doivent avoir la même taille. Pilotez "progress" de 0 à 1.

uniform sampler2D finished_texture : source_color, filter_linear;
uniform float progress : hint_range(0.0, 1.0) = 0.0;

group_uniforms brush;
uniform int strokes : hint_range(2, 12) = 5;                    // nombre de passes de pinceau
uniform float stroke_duration : hint_range(0.1, 1.0) = 0.4;     // durée d'une passe (part de la durée totale)
uniform float band_wobble : hint_range(0.0, 1.0) = 0.35;        // ondulation entre deux passes
uniform float bristle_count = 90.0;                             // nombre de poils sur la hauteur
uniform float bristle_amount : hint_range(0.0, 0.2) = 0.06;     // bord de la passe effiloché
uniform float edge_softness : hint_range(0.001, 0.05) = 0.015;  // douceur du bord de la passe
uniform float wet_edge : hint_range(0.0, 0.5) = 0.15;           // éclat de la peinture fraîche

varying vec4 tint;

void vertex() {
	tint = COLOR; // Modulate du Sprite2D
}

float hash(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

float vnoise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	float a = hash(i);
	float b = hash(i + vec2(1.0, 0.0));
	float c = hash(i + vec2(0.0, 1.0));
	float d = hash(i + vec2(1.0, 1.0));
	return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

void fragment() {
	float n = float(strokes);

	// Passe (bande horizontale) à laquelle appartient le pixel ; les limites ondulent
	float yy = UV.y * n + (vnoise(vec2(UV.x * 7.0, 1.7)) - 0.5) * band_wobble;
	float row = clamp(floor(yy), 0.0, n - 1.0);

	// Chaque passe démarre après la précédente ; la dernière finit à progress = 1
	float start = row / (n - 1.0) * (1.0 - stroke_duration);
	float t = clamp((progress - start) / stroke_duration, 0.0, 1.0);
	t = t * t * (3.0 - 2.0 * t);

	// Aller-retour : une passe sur deux va de droite à gauche
	float x = mod(row, 2.0) < 0.5 ? UV.x : 1.0 - UV.x;

	// Poils : chaque ligne de poil avance un peu différemment
	float bristle = vnoise(vec2(UV.y * bristle_count, row * 7.3));
	float front = t * (1.0 + 2.0 * bristle_amount) - bristle * bristle_amount;

	float mask = 1.0 - smoothstep(front - edge_softness, front, x);

	// Peinture fraîche : léger éclat juste derrière le pinceau
	float wet = smoothstep(front - 0.05, front - edge_softness, x) * mask;

	vec4 before = texture(TEXTURE, UV);
	vec4 after = texture(finished_texture, UV);
	after.rgb *= 1.0 + wet_edge * wet;

	COLOR = mix(before, after, mask) * tint;
}
