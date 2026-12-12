// Prototype behaviour only (the real app does this in Blazor). Sample data throughout.
const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
const fmt = n => (Math.round(n * 100) / 100).toString();
const periodWord = { day: 'today', week: 'this week', month: 'for December' };
const streakUnit = { day: 'days', week: 'weeks', month: 'months' };

function state(row) {
  const d = row.dataset, val = +d.val, goal = +d.goal;
  const brk = d.dir === 'break';
  return { d, val, goal, brk, met: !brk && val >= goal, over: brk && val > goal, p: brk ? 0 : Math.min(val / goal, 1) };
}
function metaText(s) {
  const { d, val, goal, brk } = s, w = periodWord[d.period];
  if (brk) {
    if (goal === 0) return val === 0 ? `None ${w}` : `${fmt(val)} ${w} · limit is none`;
    return s.over ? `${fmt(val)} ${w} · over the limit of ${fmt(goal)}` : `${fmt(val)} of at most ${fmt(goal)} ${w}`;
  }
  if (goal === 1 && d.unit === 'time') return val >= 1 ? (d.period === 'month' ? 'Done for December' : `Done ${w}`) : `Not yet ${w}`;
  return `${fmt(val)} of ${fmt(goal)} ${d.unit} ${w}`;
}
function render(row) {
  const s = state(row), t = $('.tile', row);
  t.style.setProperty('--p', (s.p * 100) + '%');
  t.classList.toggle('met', s.met);
  t.classList.toggle('full', s.met && !t.classList.contains('dish'));
  const ic = t.querySelector('svg.i'); if (ic && !t.querySelector('svg.i.on') && !s.brk && !t.classList.contains('dish')) { const on = ic.cloneNode(true); on.classList.add('on'); on.setAttribute('aria-hidden', 'true'); t.appendChild(on); }
  t.classList.toggle('over', s.over);
  const n = $('.notches', row);
  if (n) n.innerHTML = '<i></i>'.repeat(Math.min(s.val, 6));
  const chips = $('.chips', row);
  if (chips && s.d.style === 'dots') chips.innerHTML = Array.from({ length: s.goal }, (_, i) => `<i class="${i < s.val ? 'on' : ''}"></i>`).join('');
  if (chips && s.d.style === 'mini') {
    const hist = chips.dataset.hist.split(',').map(Number).slice(1);
    const now = s.brk ? (s.over ? 0 : 1) : (s.met ? 1 : 0); // filled = Met, for both directions
    chips.innerHTML = [...hist, now].map((v, i) => `<i class="${v ? 'on' : ''}"${i === 11 ? ' style="outline:1.5px solid var(--ink);outline-offset:1px"' : ''}></i>`).join('');
  }
  $('.meta', row).textContent = metaText(s);
  const onTrack = $$('.row', $('#today')).filter(r => { const x = state(r); return x.brk ? !x.over : x.met; }).length;
  $('#ontrack').textContent = `${onTrack} of ${$$('#today .row').length}`;
}
$$('#today .row').forEach(render);

/* ---- tap = pour one Step, hold = enter an amount ---- */
let lastAdd = null, holdTimer = null, held = false, sheetRow = null;
const toast = (msg) => { $('#toast-t').textContent = msg; $('#toast').classList.add('on'); clearTimeout(toast.t); toast.t = setTimeout(() => $('#toast').classList.remove('on'), 4000); };
function add(row, amt, note) {
  const was = state(row).met;
  row.dataset.val = fmt(+row.dataset.val + amt);
  render(row);
  const s = state(row), t = $('.tile', row);
  if (!was && s.met) { t.classList.remove('firing'); void t.offsetWidth; t.classList.add('firing'); }
  lastAdd = { row, amt };
  toast(`${s.brk ? 'Logged' : 'Added'} ${fmt(amt)} ${row.dataset.unit} · ${$('.name', row).textContent}`);
}
$('#toast-undo').onclick = () => { if (!lastAdd) return; lastAdd.row.dataset.val = fmt(+lastAdd.row.dataset.val - lastAdd.amt); render(lastAdd.row); lastAdd = null; $('#toast').classList.remove('on'); };

$$('#today .row .tile').forEach(t => {
  const row = t.closest('.row');
  t.addEventListener('pointerdown', () => { held = false; holdTimer = setTimeout(() => { held = true; openSheet(row); }, 450); });
  ['pointerup', 'pointerleave', 'pointercancel'].forEach(e => t.addEventListener(e, () => clearTimeout(holdTimer)));
  t.addEventListener('contextmenu', e => e.preventDefault());
  t.addEventListener('click', () => { if (held) { held = false; return; } add(row, +row.dataset.step); });
  t.addEventListener('keydown', e => { if (e.key === 'Enter' && e.shiftKey) { e.preventDefault(); openSheet(row); } });
});
function openSheet(row) {
  sheetRow = row; const s = state(row);
  $('#sh-name').textContent = $('.name', row).textContent;
  $('#sh-sub').textContent = metaText(s);
  $('#sh-unit').textContent = row.dataset.unit;
  $('#sh-amt').value = row.dataset.step;
  $('#sh-quick').innerHTML = [1, 2, 4].map(k => `<button type="button">${fmt(k * row.dataset.step)} ${row.dataset.unit}</button>`).join('');
  $$('#sh-quick button').forEach((b, i) => b.onclick = () => $('#sh-amt').value = fmt([1, 2, 4][i] * row.dataset.step));
  $('#scrim').classList.add('on'); $('#sheet').classList.add('on'); setTimeout(() => $('#sh-amt').select(), 50);
}
const closeSheet = () => { $('#scrim').classList.remove('on'); $('#sheet').classList.remove('on'); };
$('#scrim').onclick = closeSheet;
document.addEventListener('keydown', e => { if (e.key === 'Escape') { closeSheet(); closeSide(); } });
$('#sh-add').onclick = () => { const a = parseFloat($('#sh-amt').value.replace(',', '.')); if (a > 0) add(sheetRow, a); closeSheet(); };

/* ---- seeded sample heat maps ---- */
// Each wall has its own seed, so resizing one never rewrites another.
const gen = seed => () => (seed = (seed * 16807) % 2147483647) / 2147483647;
const lvl = rnd => { const r = rnd(); return r < .08 ? 0 : r < .18 ? 1 : r < .32 ? 2 : r < .55 ? 3 : 4; };
const cell = (l, now) => l === null ? '<span class="cell none" title="No habits yet"></span>' : `<span class="cell${now ? ' now' : ''}" data-l="${l}" title="${l * 25}% Met"></span>`;
function wall(el, levels, nowIdx, cols) {
  el.innerHTML = levels.map((l, i) => i > nowIdx ? '<span class="cell none"></span>' : cell(l, i === nowIdx)).join('');
  el.style.setProperty('--cols', cols);
}
const random = (n, seed) => { const r = gen(seed); return Array.from({ length: n }, () => lvl(r)); };
const wk = matchMedia('(min-width:860px)').matches ? 52 : 20; // wide windows show a year of daily history
wall($('#wall-day'), random(wk * 7, 7).slice(-wk * 7), wk * 7 - 2, wk); $('#day-span').textContent = `Last ${wk} weeks`;
// One weekly Habit (Gym): each week is 0% or 100%. The last 9 ended weeks are Met (9-week streak); this week isn't Met yet.
const weeks = random(52, 11).map(l => l >= 2 ? 4 : 0); weeks.fill(0, 40, 42); weeks.fill(4, 42, 51); weeks[51] = 0; // two misses in a row before the streak, so it really reset
wall($('#wall-week'), weeks, 51, 26);
// One monthly Habit (Review finances), started March: April and May missed (reset), June to December Met (7-month streak).
wall($('#wall-month'), [null, null, 4, 0, 0, 4, 4, 4, 4, 4, 4, 4], 11, 12);
wall($('#wall-habit'), random(182, 23), 180, 26);

/* ---- week strip ---- */
const week = [['Mo', 7, 100], ['Tu', 8, 100], ['We', 9, 83], ['Th', 10, 100], ['Fr', 11, 50], ['Sa', 12, 57], ['Su', 13, null]];
$('#week').innerHTML = week.map(([d, n, p], i) => `<button class="day${p === null ? ' future' : ''}${i === 5 ? ' today' : ''}" style="--p:${p ?? 0}%" ${p === null ? 'disabled' : ''} aria-label="${d} ${n}: ${p ?? 0}% met"><span class="lbl"><span>${d}</span><b>${n}</b></span><span class="lbl on" aria-hidden="true"><span>${d}</span><b>${n}</b></span></button>`).join('');

/* ---- date stepping ---- */
const days = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
let off = 0;
function step(k) {
  off = Math.max(-5, Math.min(0, off + k)); const i = 5 + off;
  $('#today-h').textContent = days[i];
  $('#pastday').hidden = off === 0; $('#pastday-t').textContent = `Logging for ${days[i]} ${7 + i} December`;
  $('#next').disabled = off === 0;
  $$('#week .day').forEach((d, j) => d.classList.toggle('sel', off !== 0 && j === i));
}
$('#prev').onclick = () => step(-1); $('#next').onclick = () => step(1); $('#totoday').onclick = () => step(-off);
$$('#week .day').forEach((d, j) => d.onclick = () => j <= 5 && step(j - 5 - off));

/* ---- navigation ---- */
function go(id) {
  document.querySelector('.app').dataset.screen = id;
  $$('.screen').forEach(s => s.classList.toggle('on', s.id === id));
  $$('.tab').forEach(t => t.toggleAttribute('aria-current', t.dataset.go === id || (id === 'archive' && t.dataset.go === 'settings')));
  $$('.tab[aria-current]').forEach(t => t.setAttribute('aria-current', 'page'));
  closeSide(); window.scrollTo(0, 0);
}
$$('[data-go]').forEach(b => b.addEventListener('click', () => go(b.dataset.go)));
const side = $('#side');
function openSide(which) { $('#detail').hidden = which !== 'detail'; $('#editor').hidden = which !== 'editor'; side.classList.add('open'); side.scrollTop = 0; }
function closeSide() { side.classList.remove('open'); $('#detail').hidden = false; $('#editor').hidden = true; }
$$('[data-close]').forEach(b => b.addEventListener('click', closeSide));

$$('#today .row .open').forEach(b => b.addEventListener('click', () => {
  const row = b.closest('.row'), s = state(row), c = row.style.getPropertyValue('--c');
  $$('#today .row').forEach(r => r.classList.toggle('sel', r === row));
  $('#d-name').textContent = $('.name', row).textContent;
  const goalWord = s.brk ? 'Limit' : 'Goal';
  $('#d-meta').textContent = `${s.brk ? 'Break' : 'Build'} · ${{ day: 'daily', week: 'weekly', month: 'monthly' }[s.d.period]} · ${goalWord} ${fmt(s.goal)} ${s.d.unit} · Step ${fmt(+s.d.step)} ${s.d.unit}`;
  const cue = $('.cue', row); $('#d-cue').textContent = cue ? `${cue.textContent}, I will ${$('.name', row).textContent.toLowerCase()}.` : '';
  $('#d-streak').textContent = $('.streak b', row).textContent; $('#d-unit').textContent = streakUnit[s.d.period];
  const dt = $('#d-tile'); dt.className = $('.tile', row).className.replace('firing', ''); dt.innerHTML = $('.tile', row).innerHTML; dt.style.cssText = `--c:${c};--p:${s.p * 100}%`;
  $('#wall-habit').style.setProperty('--c', c); $('#detail .legend').style.setProperty('--c', c);
  openSide('detail');
}));
$$('[data-edit]').forEach(b => b.addEventListener('click', () => {
  const isNew = b.dataset.edit === 'new';
  $('#e-title').textContent = isNew ? 'New habit' : 'Edit Drink water';
  $('#e-name').value = isNew ? '' : 'Drink water';
  $('#e-goal').value = isNew ? '1' : '2'; $('#e-unit').value = isNew ? 'time' : 'L'; $('#e-step').value = isNew ? '1' : '0.25';
  $('#e-cue').value = isNew ? '' : 'After I pour my coffee';
  $('#editor').classList.remove('brk'); $('#editor input[name=dir][value=build]').checked = true;
  $$('#editor input[name=dir], #editor input[name=per]').forEach(i => i.disabled = !isNew);
  openSide('editor');
}));
$$('#editor input[name=dir], #editor input[name=per]').forEach(i => i.addEventListener('change', () => {
  const dir = $('#editor input[name=dir]:checked').value, per = $('#editor input[name=per]:checked').value;
  $('#e-goal-l').textContent = `${dir === 'break' ? 'Limit' : 'Goal'} per ${per}`;
  $('#editor').classList.toggle('brk', dir === 'break'); prev();
}));

/* ---- scorecard ---- */
const entries = [['Check phone on waking', 'neg'], ['Make the bed', 'pos'], ['Coffee after lunch', 'neu'], ['Evening walk', 'pos'], ['Scroll in bed before sleep', 'neg']];
$('#scorelist').innerHTML = entries.map(([t, r], i) => `<div class="li"><div class="grow"><div class="t">${t}</div><button class="link">Make it a ${r === 'neg' ? 'Break' : 'Build'} habit</button></div>
  <div class="rate" role="radiogroup" aria-label="Rating for ${t}">${[['pos', '+', 'Positive'], ['neu', '=', 'Neutral'], ['neg', '−', 'Negative']].map(([v, g, l]) => `<label><input type="radio" name="r${i}" value="${v}" ${v === r ? 'checked' : ''}><span aria-hidden="true">${g}</span><span class="sr">${l}</span></label>`).join('')}</div></div>`).join('');

/* ---- settings & archive ---- */
$$('input[name=acc]').forEach(i => i.addEventListener('change', () => document.documentElement.dataset.accent = i.value));
$$('[data-del]').forEach(b => b.addEventListener('click', () => b.parentElement.querySelector('.confirm').classList.add('on')));
$$('[data-cancel]').forEach(b => b.addEventListener('click', () => b.closest('.confirm').classList.remove('on')));

/* ---- deep links for review captures: #maps #score #settings #archive #detail #editor #sheet ---- */
const hash = location.hash.slice(1);
if (['maps', 'score', 'settings', 'archive'].includes(hash)) go(hash);
if (hash === 'detail') $('#today .row .open').click();
if (hash === 'editor') $('[data-edit=new]').click();
if (hash === 'sheet') openSheet($('#today .row'));


/* editor live preview tile */
function prev() { const p = $('#e-prev'), brk = $('#editor').classList.contains('brk'), g = $('#editor input[name=glaze]:checked').value; p.className = brk ? 'tile brk' : 'tile full'; p.style.setProperty('--c', brk ? 'var(--g-oxblood)' : `var(--g-${g})`); }
$$('#editor input[name=glaze]').forEach(i => i.addEventListener('change', prev));
/* desktop: the open detail's row is marked from the start */
document.querySelector('.app').dataset.screen = document.querySelector('.app').dataset.screen || 'today';
if (matchMedia('(min-width:1180px)').matches) $('[data-id=water]').classList.add('sel');
