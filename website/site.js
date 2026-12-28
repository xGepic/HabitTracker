// Habitan website: the kiln's state, its controls and the CSS tiles. The 3D scene (scene.js) reads the same state.
const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
const html = document.documentElement;

// The kiln set, in the app editor's order: ten deep glazes, then a pastel of each.
const GLAZES = [['#3D6E9E', 'Schiefer', 'Slate'], ['#4F55A8', 'Indigo', 'Indigo'], ['#6E4A7E', 'Pflaume', 'Plum'], ['#B24C7C', 'Rosé', 'Rose'], ['#C4473A', 'Rot', 'Red'],
  ['#A8792A', 'Ocker', 'Ochre'], ['#6B8A3A', 'Moos', 'Moss'], ['#3F8A73', 'Jade', 'Jade'], ['#2E7C8C', 'Petrol', 'Teal'], ['#4A5559', 'Graphit', 'Graphite'],
  ['#8FBDE8', 'Himmel', 'Sky'], ['#A9AEEF', 'Immergrün', 'Periwinkle'], ['#C9A6E4', 'Lavendel', 'Lavender'], ['#F2A3C4', 'Rosa', 'Pink'], ['#F4A08F', 'Koralle', 'Coral'],
  ['#F0D264', 'Gelb', 'Yellow'], ['#BFD873', 'Limette', 'Lime'], ['#8FD9B4', 'Minze', 'Mint'], ['#86D3D8', 'Aqua', 'Aqua'], ['#D4C3A5', 'Sand', 'Sand']];

const T = {
  de: { name: '2 L Wasser', unit: { day: 'Tage in Folge', week: 'Wochen in Folge', month: 'Monate in Folge' }, short: { day: 'Tage', week: 'Wochen', month: 'Monate' },
    now: { day: 'heute', week: 'diese Woche', month: 'diesen Monat' }, steps: 'Schritte', met: 'Ziel erreicht', most: 'von höchstens', over: 'über dem Limit',
    pour: 'Eintragen', title: 'Habitan: Gewohnheiten als glasierte Kacheln' },
  en: { name: '2 L water', unit: { day: 'days in a row', week: 'weeks in a row', month: 'months in a row' }, short: { day: 'days', week: 'weeks', month: 'months' },
    now: { day: 'today', week: 'this week', month: 'this month' }, steps: 'steps', met: 'goal met', most: 'of at most', over: 'over the limit',
    pour: 'Check in', title: 'Habitan: habits as glazed tiles' }
};

// Example values: a Build Habit at 5 of 8 Steps with a Streak of 12, a Break Habit at 1 of at most 2.
export const state = { name: null, mode: 'build', period: 'day', glaze: GLAZES[0][0], steps: 5, goal: 8, streak: 12, occ: 1, limit: 2, clean: 41, taps: 0 };

// One Check-in on a tile showing `mode`. A Met Build tile starts the next Period; a Break tile over its Limit starts over.
export function tap(s, mode) {
  if (mode === 'break') { s.occ = s.occ > s.limit ? 0 : s.occ + 1; return; }
  if (s.steps >= s.goal) { s.steps = 0; return; }
  if (++s.steps === s.goal) s.streak++;
}

// What a tile showing `mode` looks like right now.
export const view = mode => mode === 'break'
  ? { mode, level: 0, occ: state.occ, over: state.occ > state.limit, met: state.occ <= state.limit }
  : { mode, level: state.steps / state.goal, occ: 0, over: false, met: state.steps >= state.goal };

const rgb = h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16));
const lum = c => { const [r, g, b] = c.map(v => (v /= 255) <= .03928 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4); return .2126 * r + .7152 * g + .0722 * b; };
const mix = (a, b, t) => a.map((v, i) => Math.round(v + (b[i] - v) * t));
const INK = [30, 42, 47];
// The glaze used as ink on the wall: darkened with ink until it reads at 4.5:1 against the tinted grout.
function glazeInk(g) {
  const c = rgb(g), bg = lum(mix([230, 234, 232], c, .18));
  let t = .2, m;
  do m = mix(c, INK, t); while ((bg + .05) / (lum(m) + .05) < 4.5 && (t += .06) < 1);
  return `rgb(${m})`;
}

// The wall: 83 past days and today. One single miss five days ago, two in a row a fortnight ago, a slow start before that.
export const WALL = Array.from({ length: 83 }, (_, i) => {
  const d = 83 - i;
  return d === 5 || d === 14 || d === 15 ? 0 : d < 14 ? 4 : Math.min(4, Math.round([4, 3, 4, 2, 4, 1, 3, 4, 0, 4, 2, 3, 4][i * 5 % 13] * (.35 + i / 90)));
});
export const MENDED = 79; // the Met day right after the single miss
const wallEl = $('#wall');
wallEl.append(...WALL.map((s, i) => { const c = document.createElement('i'); c.style.setProperty('--s', s); if (i === MENDED) c.className = 'mended'; return c; }));
wallEl.insertAdjacentHTML('beforeend', '<button type="button" class="tile slot" data-slot data-force="build" data-wall></button>');

$('#pots').innerHTML = GLAZES.map(([c, de, en], i) =>
  `<label><input type="radio" name="glaze" value="${c}"${i ? '' : ' checked'}><span style="--c:${c}"></span><span class="sr"><span lang="de">${de}</span><span lang="en">${en}</span></span></label>`).join('');

const slots = $$('.slot');
for (const el of slots) el.innerHTML = '<svg class="ico" aria-hidden="true"><use href="#drop"/></svg><i></i><i></i><i></i><span class="sr"></span>';
$('[data-twin]').setAttribute('aria-hidden', 'true');
const nameInput = $('#name');

function render() {
  const t = T[html.lang] ?? T.en, now = t.now[state.period], b = view('build'), k = view('break');
  const buildText = `${state.steps} / ${state.goal} ${t.steps} ${now}${b.met ? ' · ' + t.met : ''}`;
  const breakText = `${state.occ} ${t.most} ${state.limit} ${now}${k.over ? ' · ' + t.over : ''}`;
  const brk = state.mode === 'break';
  const text = {
    name: state.name || t.name, unit: t.unit[state.period], unitShort: t.short[state.period],
    streak: brk ? (k.over ? 0 : state.clean) : state.streak, buildStreak: state.streak,
    progress: brk ? breakText : buildText, breakProgress: breakText,
    short: brk ? `${state.occ} / ${state.limit} ${now}` : `${state.steps} / ${state.goal} ${now}`
  };
  for (const el of $$('[data-bind]')) el.textContent = text[el.dataset.bind];
  if (!state.name) nameInput.placeholder = t.name;

  for (const el of slots) {
    const v = view(el.dataset.force || state.mode);
    el.dataset.mode = v.mode;
    el.toggleAttribute('data-over', v.over);
    el.classList.toggle('met', v.met);
    el.classList.toggle('hi', v.level >= .5);
    el.style.setProperty('--p', v.level * 100 + '%');
    $$('i', el).forEach((n, i) => n.hidden = i >= v.occ);
    $('.sr', el).textContent = `${t.pour}: ${v.mode === 'break' ? breakText : buildText}`;
  }

  state.onGlaze = lum(rgb(state.glaze)) > .4 ? '#1E2A2F' : '#FFFFFF';
  html.dataset.mode = state.mode;
  html.style.setProperty('--g', state.glaze);
  html.style.setProperty('--g-ink', glazeInk(state.glaze));
  html.style.setProperty('--on-g', state.onGlaze);
  document.title = t.title;
}

function setLang(l) {
  html.lang = l;
  try { localStorage.lang = l; } catch { /* private mode: the choice lasts for this visit */ }
  for (const b of $$('.lang button')) b.setAttribute('aria-pressed', b.dataset.lang === l);
  if (!state.name) nameInput.value = T[l].name;
  render();
}

nameInput.addEventListener('input', () => { state.name = nameInput.value.trim(); render(); });
addEventListener('change', e => {
  const { name, value } = e.target;
  if (name === 'mode' || name === 'period' || name === 'glaze') { state[name] = value; render(); }
});
addEventListener('click', e => {
  const lang = e.target.closest('[data-lang]'), hit = e.target.closest('button.slot,[data-tap]');
  if (lang) setLang(lang.dataset.lang);
  if (hit) { tap(state, hit.dataset.force || state.mode); state.taps++; render(); }
});
setLang(html.lang === 'de' ? 'de' : 'en');

// Self-check of the tap rules, local only.
if (location.hostname === 'localhost') {
  const s = { steps: 7, goal: 8, streak: 1, occ: 2, limit: 2 };
  tap(s, 'build'); console.assert(s.steps === 8 && s.streak === 2, 'the eighth Step makes it Met');
  tap(s, 'build'); console.assert(s.steps === 0 && s.streak === 2, 'a Met tile starts the next Period');
  tap(s, 'break'); console.assert(s.occ === 3, 'a third occurrence is over the Limit');
  tap(s, 'break'); console.assert(s.occ === 0, 'over the Limit starts over');
}

// The 3D kiln. Reduced motion or no WebGL keeps the CSS tiles, which still pour.
const canGL = () => { try { return !!document.createElement('canvas').getContext('webgl2'); } catch { return false; } };
if (!matchMedia('(prefers-reduced-motion: reduce)').matches && canGL()) {
  Promise.all([import('./scene.js'), document.fonts.ready]).then(([m]) => {
    html.classList.add('gl');
    try { m.start({ canvas: $('#gl'), state, view, slots: $$('[data-slot]'), twinEl: $('[data-twin]'), wallEl, WALL, MENDED }); }
    catch (e) { html.classList.remove('gl'); throw e; }
  }).catch(e => console.warn('3D is off, the CSS tiles stay:', e));
}
