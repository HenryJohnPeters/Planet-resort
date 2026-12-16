// "Game shading" for the preview: the planet, buildings, paths, guests and sea drawn with the game's own lighting
// instead of three.js lights and shadow maps. The shared lighting functions are translated at load time from the
// real Assets/PlanetResort/Resources/Shaders/PRCommon.cginc (served by render.mjs at /shaders/), so a change to
// the game's lighting shows up here without touching this file. The per-shader vertex programs below are short
// hand ports of Terrain.shader, Lit.shader, Path.shader and Ocean.shader; keep them in step when those change.
//
// The game renders in gamma colour space, so vertex colours and globals are used as raw sRGB values and the
// output is written without colour-space conversion, exactly like the Unity shaders.
import * as THREE from '/node_modules/three/build/three.module.js';

let common = null;

/** Minimal HLSL → GLSL ES 3.0 translation, enough for the pure functions in PRCommon.cginc. */
function translate(src) {
  let s = src
    .replace(/^\s*#(ifndef|define|endif).*$/gm, '')
    .replace(/\binline\s+/g, '')
    .replace(/\b(float|half|fixed)([234])x([234])\b/g, 'mat$2')
    .replace(/\b(float|half|fixed)([234])\b/g, 'vec$2')
    .replace(/\bhalf\b|\bfixed\b/g, 'float')
    .replace(/\blerp\s*\(/g, 'mix(')
    .replace(/\bfrac\s*\(/g, 'fract(')
    .replace(/\bsaturate\s*\(/g, 'sat(')
    .replace(/_WorldSpaceCameraPos/g, 'cameraPosition');
  // Globals ("float4 _PR_X;") become uniforms.
  s = s.replace(/^(\s*)(vec[234]|float)\s+(_PR_\w+)\s*;/gm, '$1uniform $2 $3;');
  const helpers = `
float sat(float x) { return clamp(x, 0.0, 1.0); }
vec2 sat(vec2 x) { return clamp(x, 0.0, 1.0); }
vec3 sat(vec3 x) { return clamp(x, 0.0, 1.0); }
vec4 sat(vec4 x) { return clamp(x, 0.0, 1.0); }
`;
  return helpers + s;
}

export async function loadCommon() {
  if (common) return common;
  const r = await fetch('/shaders/PRCommon.cginc?t=' + Date.now());
  if (!r.ok) throw new Error('PRCommon.cginc → ' + r.status);
  common = translate(await r.text());
  return common;
}

// Raw gamma-space components, no colour management (Unity's Gamma colour space passes them straight through).
const hex = h => { const c = new THREE.Color(); c.r = parseInt(h.slice(1, 3), 16) / 255; c.g = parseInt(h.slice(3, 5), 16) / 255; c.b = parseInt(h.slice(5, 7), 16) / 255; return c; };
const v4 = (c, a = 1) => new THREE.Vector4(c.r, c.g, c.b, a);
const lerpC = (a, b, t) => new THREE.Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t);
const smooth = t => { t = Math.min(1, Math.max(0, t)); return t * t * (3 - 2 * t); };
const inv = (a, b, x) => (x - a) / (b - a);

/**
 * Globals exactly as PlanetView sets them (PlanetView.Build and UpdateGlobals), for a camera at 'camPos' and a
 * sun along 'sunDir' (both in viewer space; lighting is invariant under the viewer's Z mirror).
 */
export function globals(colors, radius, camPos, sunDir, time = 12.0) {
  const skyDay = hex(colors.skyDay || '#6EC3F4'), skyNight = hex(colors.skyNight || '#0B1030');
  const atmo = hex(colors.atmosphere || '#8FD3FF'), sun = hex(colors.sun || '#FFF2CC');
  const d = camPos.length(), altitude = d - radius;
  const low = 1 - smooth(inv(10, 60, altitude));
  const camDir = camPos.clone().normalize();
  const day = smooth(inv(-0.2, 0.25, camDir.dot(sunDir)));
  const sky = lerpC(skyNight.clone().multiplyScalar(0.35), lerpC(skyNight, skyDay, day), low * 0.9);
  const haze = 0.55 + (0.95 - 0.55) * low;
  const u = {
    _PR_SunDir: { value: new THREE.Vector4(sunDir.x, sunDir.y, sunDir.z, 0) },
    _PR_SunColor: { value: v4(sun.clone().multiplyScalar(1.02)) },
    _PR_AmbientDay: { value: v4(lerpC(skyDay, new THREE.Color(1, 1, 1), 0.55).multiplyScalar(0.46)) },
    _PR_AmbientNight: { value: v4(lerpC(skyNight, new THREE.Color(0.35, 0.42, 0.75), 0.55).multiplyScalar(0.62)) },
    _PR_Atmosphere: { value: v4(atmo, haze) },
    _PR_WaterShallow: { value: v4(hex(colors.water || '#45CBE6')) },
    _PR_WaterDeep: { value: v4(hex(colors.waterDeep || '#1F74BA')) },
    _PR_Foam: { value: v4(hex(colors.foam || '#FFFFFF')) },
    _PR_Wind: { value: new THREE.Vector4(1, 0, 0, 0) },
    _PR_Time: { value: time },
    _PR_Radius: { value: radius },
    _PR_Rain: { value: 0 },
    _PR_Sky: { value: v4(sky, low) },
  };
  return { uniforms: u, sky };
}

const head = `
attribute vec4 rawColor;
attribute float sway;
attribute float localY;   // model-space height above the model's base (Lit.shader reads v.vertex.y)
varying vec4 vColor;
`;

// Object → world for both plain meshes and InstancedMesh (three defines USE_INSTANCING for the latter).
const world = `
  mat4 m = modelMatrix;
  #ifdef USE_INSTANCING
    m = modelMatrix * instanceMatrix;
  #endif
  vec3 wp = (m * vec4(position, 1.0)).xyz;
  vec3 wn = normalize(mat3(m) * normal);
`;

const programs = {
  // Terrain.shader
  terrain: `void main() {${world}
    gl_Position = projectionMatrix * viewMatrix * vec4(wp, 1.0);
    vec3 c = PR_Shade(wp, wn, rawColor.rgb, 0.0);
    vColor = vec4(PR_Haze(c, wp), 1.0);
  }`,
  // Lit.shader (no wind sway: a still frame)
  lit: `void main() {${world}
    gl_Position = projectionMatrix * viewMatrix * vec4(wp, 1.0);
    vec3 c = PR_Shade(wp, wn, rawColor.rgb, rawColor.a);
    vColor = vec4(PR_Haze(c, wp), 1.0);
  }`,
  // Path.shader
  path: `void main() {${world}
    gl_Position = projectionMatrix * viewMatrix * vec4(wp, 1.0);
    vColor = vec4(PR_Haze(PR_Shade(wp, wn, rawColor.rgb, 0.0), wp), 1.0);
  }`,
};

const frag = `varying vec4 vColor; void main() { gl_FragColor = vColor; }`;

/** A material that runs one of the game's opaque vertex programs. */
export function material(kind, u, opt = {}) {
  const body = programs[kind];
  const m = new THREE.ShaderMaterial({
    uniforms: u,
    vertexShader: head + common + body,
    fragmentShader: frag,
    side: THREE.FrontSide,
  });
  if (opt.decal) { m.depthWrite = false; m.polygonOffset = true; m.polygonOffsetFactor = -1; m.polygonOffsetUnits = -1; }
  if (opt.afterSea) m.transparent = true; // drawn in the transparent pass, ordered by renderOrder
  return m;
}

/** Ocean.shader, vertex and fragment. */
export function oceanMaterial(u) {
  const vs = head + common + `
varying vec3 vWp; varying float vShallow;
void main() {
  vec3 wp = (modelMatrix * vec4(position, 1.0)).xyz;
  vec3 up = normalize(wp);
  float t = _PR_Time;
  float w1 = sin(dot(wp, vec3(0.31, 0.17, 0.23)) * 1.9 + t * 1.1);
  float w2 = sin(dot(wp, vec3(-0.19, 0.29, 0.13)) * 2.7 - t * 0.8);
  float swell = (w1 + w2) * 0.035 * (1.0 - rawColor.a * 0.8);
  wp += up * swell;
  gl_Position = projectionMatrix * viewMatrix * vec4(wp, 1.0);
  float day = PR_Day(wp);
  vec3 viewDir = normalize(cameraPosition - wp);
  float fres = pow(1.0 - sat(dot(up, viewDir)), 3.0);
  vec3 water = mix(_PR_WaterDeep.rgb, _PR_WaterShallow.rgb, rawColor.a * rawColor.a);
  water *= 0.92 + (w1 * w2) * 0.06;
  vec3 ambient = mix(_PR_AmbientNight.rgb, _PR_AmbientDay.rgb, day);
  float ndl = sat(dot(up, _PR_SunDir.xyz) * 0.6 + 0.4);
  vec3 lit = water * (ambient + PR_SunTint(wp) * ndl * day);
  vec3 sky = mix(_PR_AmbientNight.rgb * 1.5, _PR_Atmosphere.rgb, day);
  lit = mix(lit, sky, fres * 0.55);
  vec3 h = normalize(viewDir + _PR_SunDir.xyz);
  float spec = pow(sat(dot(up + vec3(w1, w2, w1 * w2) * 0.05, h)), 60.0) * day;
  lit += PR_SunTint(wp) * spec * 0.6;
  vColor = vec4(PR_Haze(lit, wp), mix(0.9, 0.5, rawColor.a));
  vWp = wp; vShallow = rawColor.a;
}`;
  const fs = common + `
varying vec4 vColor; varying vec3 vWp; varying float vShallow;
void main() {
  float wave = sin(vShallow * 34.0 - _PR_Time * 1.6 + dot(vWp, vec3(0.9, 0.7, 0.8))) * 0.5 + 0.5;
  float band = smoothstep(0.80, 0.93, vShallow) * (1.0 - smoothstep(0.985, 1.0, vShallow));
  float foam = band * smoothstep(0.35, 0.8, wave);
  float day = PR_Day(vWp) * 0.75 + 0.25;
  vec4 c = vColor;
  c.rgb = mix(c.rgb, _PR_Foam.rgb * day, foam * 0.85);
  c.a = sat(c.a + foam * 0.5);
  c.a *= 1.0 - smoothstep(0.985, 1.0, vShallow);
  gl_FragColor = c;
}`;
  return new THREE.ShaderMaterial({ uniforms: u, vertexShader: vs, fragmentShader: fs, transparent: true, depthWrite: false, side: THREE.FrontSide });
}

/** Atmosphere.shader (additive rim shell). */
export function atmosphereMaterial(u) {
  const vs = common + `
varying vec4 vColor;
void main() {
  vec3 wp = (modelMatrix * vec4(position, 1.0)).xyz;
  vec3 n = normalize(wp);
  gl_Position = projectionMatrix * viewMatrix * vec4(wp, 1.0);
  vec3 toCam = cameraPosition - wp;
  float dist = length(toCam);
  vec3 viewDir = toCam / max(dist, 0.0001);
  float ndv = sat(dot(n, viewDir));
  float rim = pow(1.0 - ndv, 3.2) * smoothstep(0.0, 0.22, ndv);
  float lit = smoothstep(-0.35, 0.45, dot(n, _PR_SunDir.xyz));
  vec3 col = mix(vec3(1.0, 0.55, 0.35), _PR_Atmosphere.rgb, smoothstep(-0.1, 0.5, dot(n, _PR_SunDir.xyz)));
  vColor = vec4(col, sat(rim * 1.1 * (0.08 + 0.92 * lit)) * smoothstep(4.0, 24.0, dist));
}`;
  return new THREE.ShaderMaterial({ uniforms: u, vertexShader: vs, fragmentShader: `varying vec4 vColor; void main(){ gl_FragColor = vColor; }`, transparent: true, depthWrite: false, blending: THREE.CustomBlending, blendSrc: THREE.SrcAlphaFactor, blendDst: THREE.OneFactor });
}

/** Sky.shader: a gradient dome around the camera pinned to the far plane, drawn after the opaque world. */
export function skyMaterial(u) {
  const vs = common + `
uniform vec4 _PR_Sky;
varying vec3 vColor;
void main() {
  vec3 wp = (modelMatrix * vec4(position, 1.0)).xyz;
  gl_Position = projectionMatrix * viewMatrix * vec4(wp, 1.0);
  gl_Position.z = gl_Position.w * (1.0 - 1.0e-5);
  vec3 camPos = cameraPosition;
  vec3 up = normalize(camPos);
  vec3 dir = normalize(wp - camPos);
  float e = dot(dir, up);
  float day = PR_Day(camPos);
  float sunUp = dot(up, _PR_SunDir.xyz);
  vec3 sky = _PR_Sky.rgb;
  vec3 haze = mix(_PR_AmbientNight.rgb * 0.8, _PR_Atmosphere.rgb, day);
  vec3 zenith = sky * 0.86;
  vec3 horizon = mix(sky, haze, 0.85);
  float golden = (1.0 - smoothstep(0.0, 0.4, sunUp)) * smoothstep(-0.3, 0.0, sunUp);
  float towardSun = sat(dot(dir, _PR_SunDir.xyz) * 0.5 + 0.5);
  horizon = mix(horizon, vec3(1.0, 0.62, 0.42), golden * towardSun * towardSun * 0.55);
  vec3 col = mix(horizon, zenith, smoothstep(-0.02, 0.55, e));
  float glow = pow(sat(dot(dir, _PR_SunDir.xyz)), 6.0) * smoothstep(-0.25, 0.1, sunUp);
  col += PR_SunTint(camPos) * glow * 0.3;
  vColor = mix(sky, col, sat(_PR_Sky.a));
}`;
  return new THREE.ShaderMaterial({ uniforms: u, vertexShader: vs, fragmentShader: `varying vec3 vColor; void main(){ gl_FragColor = vec4(vColor, 1.0); }`, depthWrite: false, side: THREE.DoubleSide });
}

/** Adds the raw (gamma) colour, sway weight and model-space height attributes the game programs read. */
export function addGameAttributes(g, m) {
  const n = m.p.length / 3;
  const raw = new Float32Array(n * 4), sway = new Float32Array(n), ly = new Float32Array(n);
  for (let i = 0; i < n; i++) {
    for (let k = 0; k < 4; k++) raw[i * 4 + k] = m.c[i * 4 + k] / 255;
    sway[i] = m.s ? (m.s[i] || 0) : 0;
    ly[i] = m.h ? m.h[i] : m.p[i * 3 + 1];
  }
  g.setAttribute('rawColor', new THREE.BufferAttribute(raw, 4));
  g.setAttribute('sway', new THREE.BufferAttribute(sway, 1));
  g.setAttribute('localY', new THREE.BufferAttribute(ly, 1));
  return g;
}

/**
 * Contact shadows, as BuildingViews draws them: a flat quad per placed item with Gfx.SoftBox (rectangles) or
 * Gfx.SoftDot (circles), alpha-blended in dark navy after the sea and paths. 'list' is the exporter's flat array:
 * centre xyz, right xyz, forward xyz, width, depth, round — in Unity space (mirrored to the viewer here).
 */
export function contactShadows(list) {
  const n = Math.floor(list.length / 12);
  const pos = new Float32Array(n * 4 * 3), uv = new Float32Array(n * 4 * 2), round = new Float32Array(n * 4), idx = [];
  for (let k = 0; k < n; k++) {
    const o = k * 12;
    const c = [list[o], list[o + 1], -list[o + 2]], r = [list[o + 3], list[o + 4], -list[o + 5]], f = [list[o + 6], list[o + 7], -list[o + 8]];
    const hw = list[o + 9] * 0.5, hd = list[o + 10] * 0.5, rd = list[o + 11];
    const corners = [[-1, -1], [-1, 1], [1, 1], [1, -1]];
    corners.forEach(([a, b], j) => {
      const v = (k * 4 + j);
      for (let i = 0; i < 3; i++) pos[v * 3 + i] = c[i] + r[i] * a * hw + f[i] * b * hd;
      uv[v * 2] = a; uv[v * 2 + 1] = b; round[v] = rd;
    });
    const b0 = k * 4; idx.push(b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3);
  }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.BufferAttribute(pos, 3));
  g.setAttribute('quv', new THREE.BufferAttribute(uv, 2));
  g.setAttribute('round', new THREE.BufferAttribute(round, 1));
  g.setIndex(idx);
  const m = new THREE.ShaderMaterial({
    vertexShader: `attribute vec2 quv; attribute float round; varying vec2 vUv; varying float vRound;
      void main(){ vUv = quv; vRound = round; gl_Position = projectionMatrix * viewMatrix * modelMatrix * vec4(position, 1.0); }`,
    fragmentShader: `varying vec2 vUv; varying float vRound;
      float hermite(float t){ t = clamp(t, 0.0, 1.0); return t * t * (3.0 - 2.0 * t); }
      void main(){
        float dot_ = 1.0 - hermite(length(vUv));
        vec2 q = max(abs(vUv) - 0.45, 0.0);
        float box = 1.0 - hermite(length(q) / 0.55);
        float a = mix(box, dot_, vRound);
        gl_FragColor = vec4(0.05, 0.07, 0.16, 0.5 * a);
      }`,
    transparent: true, depthWrite: false, side: THREE.DoubleSide,
  });
  const mesh = new THREE.Mesh(g, m); mesh.frustumCulled = false; mesh.renderOrder = 4;
  return mesh;
}
