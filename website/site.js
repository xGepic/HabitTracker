// Habitan website: the kiln's state, its controls and the CSS tiles. The 3D scene (scene.js) reads the same state.
const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
const html = document.documentElement;

// Six of the app's twenty glazes.
const GLAZES = [['#3D6E9E', 'Schiefer', 'Slate'], ['#6E4A7E', 'Pflaume', 'Plum'], ['#B24C7C', 'Rosé', 'Rose'], ['#A8792A', 'Ocker', 'Ochre'], ['#3F8A73', 'Jade', 'Jade'], ['#F0D264', 'Gelb', 'Yellow']];

// The example Habits a visitor clicks through: `done` of `goal`, one Step is `step`. For the Break Habit `goal` is its Limit and `done` counts occurrences.
const HABITS = {
  water: { icon: 'drop', mode: 'build', period: 'day', done: 1.25, goal: 2, step: .25, unit: 'L', streak: 12, glaze: '#3D6E9E', de: ['Wasser', '2 L am Tag'], en: ['Water', '2 L a day'] },
  gym: { icon: 'gym', mode: 'build', period: 'week', done: 1, goal: 3, step: 1, unit: '', streak: 9, glaze: '#3F8A73', de: ['Gym', '3-mal pro Woche'], en: ['Gym', '3 times a week'] },
  save: { icon: 'purse', mode: 'build', period: 'month', done: 100, goal: 200, step: 50, unit: '€', streak: 4, glaze: '#A8792A', de: ['Sparen', '200 € im Monat'], en: ['Saving', '€200 a month'] },
  coffee: { icon: 'cup', mode: 'break', period: 'day', done: 1, goal: 2, step: 1, unit: '', streak: 41, de: ['Kaffee', 'höchstens 2 am Tag'], en: ['Coffee', 'at most 2 a day'] }
};

const T = {
  de: { unit: { day: 'Tage in Folge', week: 'Wochen in Folge', month: 'Monate in Folge' }, short: { day: 'Tage', week: 'Wochen', month: 'Monate' },
    now: { day: 'heute', week: 'diese Woche', month: 'diesen Monat' }, met: 'Ziel erreicht', most: 'von höchstens', over: 'über dem Limit',
    pour: 'Eintragen', title: 'Habitan: Gewohnheiten als glasierte Kacheln' },
  en: { unit: { day: 'days in a row', week: 'weeks in a row', month: 'months in a row' }, short: { day: 'days', week: 'weeks', month: 'months' },
    now: { day: 'today', week: 'this week', month: 'this month' }, met: 'goal met', most: 'of at most', over: 'over the limit',
    pour: 'Check in', title: 'Habitan: habits as glazed tiles' }
};

// `habit` is the one chosen. `build` is the Build Habit chosen last: the page wears its glaze, also while the Break Habit is up.
// The wall always shows Water, the daily example: its tiles are days, and its Streak is the one the wall's misses add up to.
export const state = { habit: 'water', build: 'water', mode: 'build', glaze: HABITS.water.glaze, taps: 0 };
const habitOf = mode => HABITS[mode] || HABITS[mode === 'break' ? 'coffee' : state.build];   // a slot may force a Direction or one Habit

// One Check-in: one Step, or one occurrence. Nothing resets: like the app, it counts on past the Goal or the Limit. Reaching the Goal extends the Streak once.
export function tap(h) {
  const was = h.done >= h.goal;
  h.done += h.step;
  if (h.mode === 'build' && !was && h.done >= h.goal) h.streak++;
}

// What a tile showing `mode` looks like right now.
export const view = mode => {
  const h = habitOf(mode), brk = h.mode === 'break';
  return { mode: h.mode, icon: h.icon, level: brk ? 0 : Math.min(1, h.done / h.goal), occ: brk ? h.done : 0, over: brk && h.done > h.goal, met: brk ? h.done <= h.goal : h.done >= h.goal };
};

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
wallEl.insertAdjacentHTML('beforeend', '<button type="button" class="tile slot" data-slot data-force="water" data-wall></button>');

$('#habits').innerHTML = Object.entries(HABITS).map(([key, h], i) =>
  `<label data-mode="${h.mode}"><input type="radio" name="habit" value="${key}"${i ? '' : ' checked'}><span><svg aria-hidden="true"><use href="#${h.icon}"/></svg>` +
  `<b><span lang="de">${h.de[0]}</span><span lang="en">${h.en[0]}</span></b><small><span lang="de">${h.de[1]}</span><span lang="en">${h.en[1]}</span></small></span></label>`).join('');
$('#pots').innerHTML = GLAZES.map(([c, de, en]) =>
  `<label><input type="radio" name="glaze" value="${c}"><span style="--c:${c}"></span><span class="sr"><span lang="de">${de}</span><span lang="en">${en}</span></span></label>`).join('');

const slots = $$('.slot');
for (const el of slots) el.innerHTML = '<svg class="ico" aria-hidden="true"><use href="#drop"/></svg><i></i><i></i><i></i><span class="sr"></span>';
$('[data-twin]').setAttribute('aria-hidden', 'true');

let booted = false;

function render() {
  const lang = html.lang === 'de' ? 'de' : 'en', t = T[lang], h = HABITS[state.habit], B = HABITS[state.build], brk = h.mode === 'break';
  const num = n => n.toLocaleString(lang), amount = h => `${num(h.done)} / ${num(h.goal)}${h.unit && ' ' + h.unit}`;
  // A Habit's Progress in words, in its own unit.
  const line = h => {
    const v = view(h.mode), now = t.now[h.period];
    return h.mode === 'break' ? `${h.done} ${t.most} ${h.goal} ${now}${v.over ? ' · ' + t.over : ''}` : `${amount(h)} ${now}${v.met ? ' · ' + t.met : ''}`;
  };
  const text = {
    name: h[lang][0], unit: t.unit[h.period], unitShort: t.short[h.period], wallUnit: t.unit.day,
    streak: brk && view('break').over ? 0 : h.streak, wallStreak: HABITS.water.streak,
    caption: `${h[lang][0]} · ${line(h)}`, breakProgress: line(HABITS.coffee),
    short: `${amount(h)} ${t.now[h.period]}`, step: `+${num(h.step)}${h.unit && ' ' + h.unit}`
  };
  for (const el of $$('[data-bind]')) {
    const s = text[el.dataset.bind], set = () => el.textContent = s;
    booted && el.closest('.window') ? setTimeout(set, 650) : set();   // the PC catches up a moment later, text and tile together
  }
  booted = true;

  for (const el of slots) {
    const v = view(el.dataset.force || state.mode);
    el.dataset.mode = v.mode;
    el.toggleAttribute('data-over', v.over);
    el.classList.toggle('met', v.met);
    el.classList.toggle('hi', v.level >= .5);
    el.style.setProperty('--p', v.level * 100 + '%');
    $$('i', el).forEach((n, i) => n.hidden = i >= v.occ);
    $('use', el).setAttribute('href', '#' + v.icon);
    $('.sr', el).textContent = `${t.pour}: ${line(habitOf(v.mode))}`;
  }

  state.glaze = B.glaze;
  for (const pot of $$('#pots input')) pot.checked = pot.value === state.glaze;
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
  render();
}

// Every change travels to the PC: a dot runs along the OneDrive line while the PC's copy waits its 650 ms.
const cloud = $('.cloud'), pulse = () => { cloud.classList.remove('go'); void cloud.offsetWidth; cloud.classList.add('go'); };

addEventListener('submit', e => e.preventDefault());
addEventListener('change', e => {
  const { name, value } = e.target;
  if (name === 'habit') { state.habit = value; state.mode = HABITS[value].mode; if (state.mode === 'build') state.build = value; }
  else if (name === 'glaze') HABITS[state.build].glaze = value;
  else return;
  render(); pulse();
});
addEventListener('click', e => {
  const lang = e.target.closest('[data-lang]'), hit = e.target.closest('button.slot,[data-tap]');
  if (lang) setLang(lang.dataset.lang);
  if (hit) { tap(habitOf(hit.dataset.force || state.mode)); state.taps++; render(); pulse(); }
});
setLang(html.lang === 'de' ? 'de' : 'en');

// Self-check of the tap rules, local only.
if (location.hostname === 'localhost') {
  const s = { mode: 'build', done: 1.75, goal: 2, step: .25, streak: 1 }, b = { mode: 'break', done: 2, goal: 2, step: 1, streak: 5 };
  tap(s); console.assert(s.done === 2 && s.streak === 2, 'the Step that reaches the Goal extends the Streak');
  tap(s); console.assert(s.done === 2.25 && s.streak === 2, 'past the Goal it counts on and the Streak grows once');
  tap(b); console.assert(b.done === 3 && b.streak === 5, 'a third occurrence is over the Limit, and nothing resets');
  console.assert(view('water').icon === 'drop' && view('break').icon === 'cup', 'a slot can force one Habit or a Direction');
}

// On phones the stage sticks and paints the wall's grid over what scrolls beneath; this keeps its lines in register with the page's.
const stage = $('.stage'), register = () => {
  const r = stage.getBoundingClientRect();
  stage.style.backgroundPosition = `${-r.left - scrollX}px ${-r.top - scrollY}px`;
};
addEventListener('scroll', register, { passive: true });
new ResizeObserver(register).observe(document.body);   // also fires when fonts or the language move the stage

// On a Windows PC the Windows download leads.
if (/Windows/.test(navigator.userAgent)) for (const dl of $$('.dl')) {
  const [a, w] = dl.children; dl.prepend(w); [a.className, w.className] = [w.className, a.className];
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
