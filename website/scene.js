// Habitan website: the 3D kiln. One ceramic tile follows the page's slots as you scroll. 1 world unit = 1 CSS px at z = 0.
import * as THREE from './vendor/three.module.min.js';
import { RoomEnvironment } from './vendor/RoomEnvironment.js';

const D = .16, B = .022, FOV = 30;   // tile depth and bevel in tile widths, camera field of view
const SUNK = '#DDE3E0', BISQUE = '#F7F9F8', INK = '#1E2A2F', BRK = '#8E2B2B', ACC = '#2747A8', GOLD = '#D9B145';
const FIT = .88;   // turned and lifted, the tile projects about a tenth larger than it is drawn; this keeps it and its Met rim inside the slot's margins
const col = h => new THREE.Color(h);
const damp = (dt, k) => 1 - Math.exp(-dt * k);
const sstep = (a, b, x) => { x = Math.min(1, Math.max(0, (x - a) / (b - a))); return x * x * (3 - 2 * x); };

function rr(w, r) {   // a rounded square outline, centred
  const h = w / 2, s = new THREE.Shape();
  s.moveTo(-h + r, -h); s.lineTo(h - r, -h); s.quadraticCurveTo(h, -h, h, -h + r); s.lineTo(h, h - r); s.quadraticCurveTo(h, h, h - r, h);
  s.lineTo(-h + r, h); s.quadraticCurveTo(-h, h, -h, h - r); s.lineTo(-h, -h + r); s.quadraticCurveTo(-h, -h, -h + r, -h);
  return s;
}
// ExtrudeGeometry shades every facet flat. This averages the normals of faces that meet at less than 40 degrees, so bevels and corners turn smooth and real edges stay sharp.
function smooth(geo) {
  const p = geo.attributes.position, n = new Float32Array(p.count * 3), faces = [], at = new Map(), v = [0, 1, 2].map(() => new THREE.Vector3());
  const key = i => `${Math.round(p.getX(i) * 1e4)},${Math.round(p.getY(i) * 1e4)},${Math.round(p.getZ(i) * 1e4)}`;
  for (let i = 0; i < p.count; i += 3) {
    v.forEach((w, j) => w.fromBufferAttribute(p, i + j));
    const f = { area: v[1].clone().sub(v[0]).cross(v[2].clone().sub(v[0])) }; f.unit = f.area.clone().normalize(); faces.push(f);
    for (let j = 0; j < 3; j++) { const k = key(i + j); at.has(k) ? at.get(k).push(f) : at.set(k, [f]); }
  }
  for (let i = 0; i < p.count; i++) {
    const me = faces[i / 3 | 0], sum = new THREE.Vector3();
    for (const f of at.get(key(i))) if (f.unit.dot(me.unit) > .766) sum.add(f.area);
    sum.normalize().toArray(n, i * 3);
  }
  geo.setAttribute('normal', new THREE.BufferAttribute(n, 3));
  return geo;
}
const slab = (shape, depth, b) => smooth(new THREE.ExtrudeGeometry(shape, { depth: depth - 2 * b, bevelEnabled: true, bevelThickness: b, bevelSize: b, bevelSegments: 4, curveSegments: 12 }).center());
const frame = (outer, inner, r, depth, b) => { const s = rr(outer, r); s.holes.push(rr(inner, r * inner / outer)); return slab(s, depth, b); };

const tileGeo = slab(rr(1 - 2 * B, .12), D, B);
const rimGeo = frame(1.14, 1.09, .165, D * .6, .012);     // the Met rim, a gap away from the tile
const brkGeo = frame(.93, .83, .11, .03, .008);        // the Break outline, raised on the face
const icoGeo = new THREE.PlaneGeometry(.4, .4);
const notchGeo = new THREE.BoxGeometry(.05, .13, .03);
const bar = new THREE.Shape(); bar.absarc(-.11, 0, .025, Math.PI / 2, Math.PI * 1.5); bar.absarc(.11, 0, .025, -Math.PI / 2, Math.PI / 2);
const barGeo = new THREE.ShapeGeometry(bar, 8);
// The meniscus: a lip on the glaze line that stands higher at the tile's edges than in the middle.
const lip = new THREE.Shape(); lip.moveTo(-.482, -.012); lip.lineTo(.482, -.012); lip.lineTo(.482, .042); lip.quadraticCurveTo(0, -.03, -.482, .042); lip.closePath();
const lipGeo = new THREE.ShapeGeometry(lip, 20);   // the gloss highlight, top left on every glazed tile

function iconTexture(symbol) {   // drawn from the page's own icon symbol, so both forms of the tile show the same paths
  const c = document.createElement('canvas'); c.width = c.height = 256;
  const x = c.getContext('2d'); x.scale(256 / 24, 256 / 24); x.fillStyle = x.strokeStyle = '#fff'; x.lineWidth = 2;
  for (const p of symbol.querySelectorAll('path')) { const d = new Path2D(p.getAttribute('d')); p.hasAttribute('stroke') ? x.stroke(d) : x.fill(d); }
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}

function makeTile(icons) {
  const g = new THREE.Group(), clip = new THREE.Plane(), clipUp = new THREE.Plane();
  const phys = o => new THREE.MeshPhysicalMaterial({ roughness: .2, clearcoat: 1, clearcoatRoughness: .03, ...o });
  const decal = o => new THREE.MeshBasicMaterial({ map: icons.drop, transparent: true, depthWrite: false, toneMapped: false, ...o });
  const add = (geo, mat, z = 0, shadow = true) => { const m = new THREE.Mesh(geo, mat); m.position.z = z; m.castShadow = shadow; g.add(m); return m; };
  const face = D / 2 + .008;
  const body = add(tileGeo, phys({ roughness: .62, clearcoat: .3, clearcoatRoughness: .4 }));
  // The glaze is a glossy shell around the body, cut off at the fill level: a tile dipped in glaze.
  const glaze = add(tileGeo, phys({ clippingPlanes: [clip] }), 0, false); glaze.scale.set(1.012, 1.012, 1.06);
  const rim = add(rimGeo, phys({ color: col(ACC) }));
  const brk = add(brkGeo, phys({ color: col(BRK) }), D / 2 + .015);
  const notches = [0, 1, 2].map(i => { const n = add(notchGeo, brk.material, D / 2 + .015); n.position.x = -.3 + i * .09; n.position.y = .27; return n; });
  const icoHi = add(icoGeo, decal({ clippingPlanes: [clip] }), face, false);      // the icon where glaze covers it
  const icoLo = add(icoGeo, decal({ clippingPlanes: [clipUp] }), face, false);    // and above the glaze
  const icoBrk = add(icoGeo, decal({ color: col(BRK) }), face, false);
  const meniscus = add(lipGeo, phys({}), D / 2 * 1.06 + .001, false);
  const gloss = add(barGeo, new THREE.MeshBasicMaterial({ transparent: true, opacity: .5, depthWrite: false, toneMapped: false }), face, false);
  gloss.position.x = -.265; gloss.position.y = .385;
  const t = {
    g, level: 0, vel: 0, rimS: 0,
    // v: what to show {mode, icon, level, occ, over, met}; G: the glaze colour; onG: ink that reads on the glaze
    update(v, G, onG, dt, rimCol) {
      t.vel += ((v.level - t.level) * 90 - t.vel * 11) * dt; t.level += t.vel * dt;   // a spring: the pour overshoots, then settles
      const build = v.mode !== 'break';
      body.material.color.copy(build ? col(SUNK).lerp(G, .18) : col(BISQUE).lerp(col(BRK), v.over ? .16 : 0));
      glaze.material.color.copy(G); glaze.visible = build && t.level > .004;
      t.rimS += ((v.met ? 1 : 0) - t.rimS) * damp(dt, 9);
      rim.visible = t.rimS > .02; rim.scale.setScalar(.85 + .15 * t.rimS); rim.material.color.copy(rimCol);   // the rim fires out from under the tile
      brk.visible = icoBrk.visible = !build; notches.forEach((n, i) => n.visible = !build && i < v.occ);
      icoHi.visible = icoLo.visible = gloss.visible = build;
      icoHi.material.map = icoLo.material.map = icoBrk.material.map = icons[v.icon];
      icoHi.material.color.set(onG); icoLo.material.color.copy(G).lerp(col(INK), .4);
      g.updateMatrixWorld();
      const y = -.52 + t.level * 1.04;
      meniscus.visible = glaze.visible && t.level > .06 && t.level < .96; meniscus.position.y = y; meniscus.material.color.copy(G);
      clip.setComponents(0, -1, 0, y).applyMatrix4(g.matrixWorld); clipUp.setComponents(0, 1, 0, -y).applyMatrix4(g.matrixWorld);
    }
  };
  return t;
}

export function start({ canvas, state, view, slots, twinEl, wallEl, WALL, MENDED }) {
  const renderer = new THREE.WebGLRenderer({ canvas, alpha: true, antialias: true });
  renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
  renderer.localClippingEnabled = true;
  renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.VSMShadowMap;
  renderer.toneMapping = THREE.NeutralToneMapping;
  const scene = new THREE.Scene();
  scene.environment = new THREE.PMREMGenerator(renderer).fromScene(new RoomEnvironment(), .04).texture;
  scene.environmentIntensity = .6;
  const cam = new THREE.PerspectiveCamera(FOV, 1, 50, 20000);
  const sun = new THREE.DirectionalLight(0xffffff, 1.3);
  sun.castShadow = true; sun.shadow.mapSize.set(2048, 2048); sun.shadow.radius = 10; sun.shadow.blurSamples = 16; sun.shadow.bias = -.0004;
  // The page is the wall: an invisible plane at z = 0 that only catches shadows.
  const floor = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), new THREE.ShadowMaterial({ opacity: .2, depthWrite: false }));
  floor.receiveShadow = true;
  // A lamp that follows the pointer, so the gloss moves across the glaze.
  const lamp = new THREE.PointLight(0xffffff, 1.1, 0, 0);
  scene.add(sun, floor, lamp);

  // The wall of twelve weeks: one instanced tile per past day, on the five-step ramp.
  const wall = new THREE.Group();
  const cells = new THREE.InstancedMesh(tileGeo, new THREE.MeshPhysicalMaterial({ roughness: .5, clearcoat: .25, clearcoatRoughness: .3 }), WALL.length)   // matter than the hero tile, so glare never hides the ramp;
  cells.castShadow = true;
  const seam = new THREE.Mesh(new THREE.BoxGeometry(.95, .11, .03), new THREE.MeshPhysicalMaterial({ color: col(GOLD), metalness: .6, roughness: .3 }));
  seam.rotation.z = .6;
  wall.add(cells, seam); scene.add(wall);
  let pitch = 0, cell = 0;
  const cellPos = i => new THREE.Vector3((Math.floor(i / 7) - 5.5) * pitch, (3 - i % 7) * pitch, cell * D / 2);
  function layoutWall() {
    cell = wallEl.firstElementChild.offsetWidth; pitch = cell + parseFloat(getComputedStyle(wallEl).columnGap);
    const m = new THREE.Matrix4(), q = new THREE.Quaternion(), s = new THREE.Vector3(cell, cell, cell);
    WALL.forEach((_, i) => cells.setMatrixAt(i, m.compose(cellPos(i), q, s)));
    cells.instanceMatrix.needsUpdate = true;
    seam.scale.setScalar(cell); seam.position.copy(cellPos(MENDED)).z = cell * (D + .02);
  }

  const icons = Object.fromEntries([...document.querySelectorAll('symbol')].map(sym => [sym.id, iconTexture(sym)]));
  const main = makeTile(icons), twin = makeTile(icons), accent = col(ACC), bisque = col(BISQUE);
  scene.add(main.g, twin.g);

  let W = 1, H = 1;
  function resize() {
    W = canvas.clientWidth; H = canvas.clientHeight;
    renderer.setSize(W, H, false);
    cam.aspect = W / H; cam.position.z = H / 2 / Math.tan(FOV * Math.PI / 360); cam.updateProjectionMatrix();
    floor.scale.set(W * 3, H * 3, 1);
    const r = Math.hypot(W, H) * .75, sc = sun.shadow.camera;
    sun.position.set(-.38, .6, 1).multiplyScalar(r * 2.2);
    Object.assign(sc, { left: -r, right: r, top: r, bottom: -r, near: 1, far: r * 6 }); sc.updateProjectionMatrix();
    layoutWall();
  }
  addEventListener('resize', resize); resize();

  const ptr = new THREE.Vector2(-.6, -.7), tp = ptr.clone();   // until the pointer moves, the highlight rests top left, by the gloss bar
  addEventListener('pointermove', e => ptr.set(e.clientX / W * 2 - 1, e.clientY / H * 2 - 1));

  // Where a slot wants the tile: centre, size, rotation, and which Direction it shows.
  function target(el) {
    const r = el.getBoundingClientRect(), d = el.dataset, onWall = 'wall' in d, s = r.width * (onWall ? 1 : FIT);
    const o = { s, cy: r.top + r.height / 2, rx: +d.rx || 0, ry: +d.ry || 0, mode: d.force || state.mode, tilt: onWall ? 0 : 1, light: 'rim' in d ? 1 : 0,
      p: new THREE.Vector3(r.left + r.width / 2 - W / 2, H / 2 - (r.top + r.height / 2), s * (D / 2 + (+d.lift || 0))) };
    if (onWall) {   // today's tile sits in the wall, so it takes the wall's transform
      o.p.set(o.p.x - wall.position.x, o.p.y - wall.position.y, s * D / 2).applyMatrix4(wall.matrixWorld);
      o.rx = wall.rotation.x; o.ry = wall.rotation.y;
    }
    // on a device the tile lies on a CSS plane, which is drawn as seen head-on: undo the camera's view from the side, so the tile shows the faces its device shows
    if ('flat' in d) { o.ry -= Math.atan(o.p.x / cam.position.z); o.rx += Math.atan(o.p.y / cam.position.z); }
    return o;
  }

  const phone = slots.findIndex(s => s.closest('.phone')), G = col(state.glaze);
  let uS = 0, pending = state.mode, shown = state.mode, flip = 0, press = 0, sweep = 0, taps = state.taps, wasMet = true, wasIcon = '', twinV = view(shown), vKey = '';
  let last = performance.now();
  renderer.setAnimationLoop(now => {
    const dt = Math.min((now - last) / 1000, .033); last = now;
    tp.lerp(ptr, damp(dt, 5)); G.lerp(col(state.glaze), damp(dt, 6));

    // the wall turns a little as it passes; it is lifted so no corner dips behind the page
    const wr = wallEl.getBoundingClientRect(), wy = wr.top + wr.height / 2;
    wall.visible = wr.bottom > -H && wr.top < 2 * H;
    wall.rotation.set((wy / H - .5) * .2 + tp.y * .04, -.06 + tp.x * .07, 0);
    wall.position.set(wr.left + wr.width / 2 - W / 2, H / 2 - wy, wr.width / 2 * Math.abs(Math.sin(wall.rotation.y)) + wr.height / 2 * Math.abs(Math.sin(wall.rotation.x)));
    wall.updateMatrixWorld();
    WALL.forEach((s, i) => cells.setColorAt(i, col(SUNK).lerp(G, s / 4))); cells.instanceColor.needsUpdate = true;

    // the tile stays in its slot and scrolls with the page; it flies on just before the next slot enters the viewport and has landed once that slot is in view
    const ts = slots.map(target);
    let i = 0; while (i < ts.length - 2 && ts[i + 1].cy <= H / 2) i++;
    const u = i + sstep(0, 1, (H * 1.25 - ts[i + 1].cy) / (H * .4));
    uS += (u - uS) * damp(dt, 7);
    const a = Math.min(Math.floor(uS), ts.length - 2), f = uS - a, A = ts[a], Z = ts[a + 1], arc = Math.sin(f * Math.PI);
    const lerp = k => A[k] + (Z[k] - A[k]) * f;

    // a change of Direction flips the tile; its face changes while it is edge-on
    const want = f < .5 ? A.mode : Z.mode;
    if (want !== pending) { if (view(want).icon !== view(pending).icon) flip = Math.PI; pending = want; }   // the same Habit under another name needs no flip
    flip *= Math.exp(-dt * 5); if (flip < .01) flip = 0;
    if (flip < Math.PI / 2) shown = pending;
    const spin = flip > Math.PI / 2 ? Math.PI - flip : -flip;

    const v = view(shown);
    if (state.taps !== taps) { taps = state.taps; press = 1; }
    if (v.met && !wasMet && v.mode === 'build' && v.icon === wasIcon) sweep = 1;   // Met: the tile swings once, so the light sweeps its gloss
    wasMet = v.met; wasIcon = v.icon;
    press += -press * damp(dt, 10); sweep = Math.max(0, sweep - dt * 1.4);

    main.g.position.lerpVectors(A.p, Z.p, f); main.g.position.z += arc * 120;
    main.g.scale.setScalar(lerp('s') * (1 - .05 * press));   // wall cells and today's tile share one size, so no FIT there
    const tilt = lerp('tilt');
    main.g.rotation.set(lerp('rx') + tp.y * .14 * tilt, lerp('ry') + tp.x * .2 * tilt + arc * .5 + spin + Math.sin(sweep * Math.PI) * .45, 0);
    main.update(v, G, state.onGlaze, dt, accent.clone().lerp(bisque, lerp('light')));   // on the cobalt field the rim turns bisque
    // the lamp sits where the camera would see it mirrored in the tile's face, nudged by the pointer: a highlight that is always on the glaze
    const n = new THREE.Vector3(0, 0, 1).applyQuaternion(main.g.quaternion), eye = cam.position.clone().sub(main.g.position).normalize();
    const reach = main.g.scale.x * 2.2;   // the lamp's distance follows the tile's size, so the glint keeps its proportion on a small tile
    lamp.position.copy(n).multiplyScalar(2 * n.dot(eye)).sub(eye).multiplyScalar(reach).add(main.g.position);
    lamp.position.x += tp.x * reach * .6; lamp.position.y -= tp.y * reach * .6;
    lamp.intensity = .08 * Math.min(1, main.g.scale.x / 260);   // dimmed while the tile is small, so the lamp never washes out the wall's ramp

    // the PC's tile catches up a moment after the phone's
    const key = JSON.stringify(v);
    if (key !== vKey) { vKey = key; setTimeout(() => twinV = v, 650); }
    const tw = target(twinEl), wgt = Math.max(0, 1 - Math.abs(uS - phone) * 1.5);
    twin.g.visible = wgt > .01;
    if (twin.g.visible) {
      twin.g.position.copy(tw.p); twin.g.scale.setScalar(tw.s * wgt);
      twin.g.rotation.set(tw.rx + tp.y * .14, tw.ry + tp.x * .2, 0);
      twin.update(twinV, G, state.onGlaze, dt, accent);
    }
    renderer.render(scene, cam);
  });
}
