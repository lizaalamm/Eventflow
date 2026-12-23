/* EventFlow client — plain JS, no build step. */

const app = document.getElementById('app');
const $ = sel => document.querySelector(sel);

/* ------------------------------------------------------------------ state */
const S = {
  token: localStorage.getItem('ef_token') || '',
  role: localStorage.getItem('ef_role') || '',
  name: localStorage.getItem('ef_name') || '',
  email: localStorage.getItem('ef_email') || '',
  university: localStorage.getItem('ef_uni') || '',
  pendingEmail: sessionStorage.getItem('ef_pending') || '',
  route: location.hash.replace('#', '') || 'home',
  category: 'All',
  query: '',
  filter: 'All',
  view: 'grid',
  when: 'any'
};

function setSession(o) {
  Object.assign(S, o);
  if (o.token !== undefined) { S.token = o.token; o.token ? localStorage.setItem('ef_token', o.token) : localStorage.removeItem('ef_token'); }
  ['role', 'name', 'email', 'university'].forEach(k => {
    if (o[k] !== undefined) { S[k] = o[k]; o[k] ? localStorage.setItem('ef_' + (k === 'university' ? 'uni' : k), o[k]) : localStorage.removeItem('ef_' + (k === 'university' ? 'uni' : k)); }
  });
}
function clearSession() {
  localStorage.removeItem('ef_token'); localStorage.removeItem('ef_role');
  localStorage.removeItem('ef_name'); localStorage.removeItem('ef_email'); localStorage.removeItem('ef_uni');
  sessionStorage.removeItem('ef_pending');
  Object.assign(S, { token: '', role: '', name: '', email: '', university: '', pendingEmail: '' });
}

/* ------------------------------------------------------------------- api */
async function api(path, body, method) {
  const m = method || (body === undefined ? 'GET' : 'POST');
  const res = await fetch('/api/' + path, {
    method: m,
    headers: { 'Content-Type': 'application/json', ...(S.token && { Authorization: 'Bearer ' + S.token }) },
    body: body === undefined ? undefined : JSON.stringify(body)
  });
  if (res.status === 204) return null;
  const text = await res.text();
  let data = null;
  try { data = text ? JSON.parse(text) : null; } catch { data = null; }
  if (!res.ok) {
    // Only tear down a *live* session on 401 — never mid-login (re-rendering
    // here would detach the form and swallow the error message).
    const hadSession = !!S.token;
    if (res.status === 401 && hadSession) { clearSession(); render(); }
    const fallback = res.status === 401
      ? (hadSession ? 'Your session ended. Log in again.' : 'Wrong email or password.')
      : 'Request failed (' + res.status + ')';
    throw new Error((data && data.error) || fallback);
  }
  return data;
}

/* ----------------------------------------------------------------- utils */
const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const initials = n => String(n || '?').split(' ').filter(Boolean).slice(0, 2).map(w => w[0]).join('').toUpperCase();
const D = v => new Date(v);
const fmtDate = v => D(v).toLocaleDateString(undefined, { day: '2-digit', month: 'short', year: 'numeric' });
const fmtTime = v => D(v).toLocaleTimeString(undefined, { hour: 'numeric', minute: '2-digit' });
const fmtDay = v => D(v).toLocaleDateString(undefined, { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' });
const sameDay = (a, b) => D(a).toDateString() === D(b).toDateString();
const feeOf = e => e.fee || 0;
const isFree = e => !feeOf(e);
const money = n => 'Rs. ' + Number(n || 0).toLocaleString();
const daysLeft = v => Math.max(0, Math.ceil((D(v) - Date.now()) / 86400000));

const CATS = [
  { name: 'All', icon: 'grid' },
  { name: 'Workshops', icon: 'wrench' },
  { name: 'Seminars', icon: 'mic' },
  { name: 'Competitions', icon: 'trophy' },
  { name: 'Sports', icon: 'ball' },
  { name: 'Social', icon: 'smile' },
  { name: 'Conferences', icon: 'building' }
];

const DEPARTMENTS = ['Computer Science', 'Electrical Engineering', 'Mechanical Engineering', 'Business Administration', 'Mathematics', 'Physics', 'Media Studies', 'Law'];
const PROGRAMS = ['BS', 'BBA', 'BSc', 'BEd', 'MS', 'MBA', 'MPhil', 'PhD'];

const GRADIENTS = {
  All: 'linear-gradient(135deg,#172554,#2b3f8f 55%,#4568DC)',
  Workshops: 'linear-gradient(135deg,#312E81,#4F46E5 60%,#818CF8)',
  Seminars: 'linear-gradient(135deg,#1E3A8A,#2563EB 60%,#60A5FA)',
  Competitions: 'linear-gradient(135deg,#78350F,#D97706 55%,#FCD34D)',
  Sports: 'linear-gradient(135deg,#064E3B,#059669 60%,#6EE7B7)',
  Social: 'linear-gradient(135deg,#4C1D95,#7C3AED 60%,#C4B5FD)',
  Conferences: 'linear-gradient(135deg,#115E59,#0D9488 60%,#5EEAD4)'
};
const grad = e => GRADIENTS[(e && e.category) || 'All'] || GRADIENTS.All;
const gradClass = c => 'grad-' + String(c || 'all').toLowerCase();

const ICONS = {
  home: '<path d="M3 10.5 12 3l9 7.5V21a1 1 0 0 1-1 1h-5v-7H9v7H4a1 1 0 0 1-1-1z"/>',
  explore: '<circle cx="11" cy="11" r="7"/><path d="m20 20-3.5-3.5"/>',
  ticket: '<path d="M3 8a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2v2a2 2 0 0 0 0 4v2a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-2a2 2 0 0 0 0-4z"/><path d="M14 6v12" stroke-dasharray="2 3"/>',
  bell: '<path d="M18 8a6 6 0 1 0-12 0c0 7-3 8-3 8h18s-3-1-3-8"/><path d="M13.7 21a2 2 0 0 1-3.4 0"/>',
  user: '<circle cx="12" cy="8" r="4"/><path d="M4 21a8 8 0 0 1 16 0"/>',
  users: '<circle cx="9" cy="8" r="3.5"/><path d="M2 21a7 7 0 0 1 14 0"/><path d="M16 4.5a3.5 3.5 0 0 1 0 7"/><path d="M18 14a7 7 0 0 1 4 7"/>',
  calendar: '<rect x="3" y="5" width="18" height="16" rx="2"/><path d="M8 3v4M16 3v4M3 10h18"/>',
  chart: '<path d="M4 20V10M10 20V4M16 20v-7M22 20H2"/>',
  check: '<path d="m5 13 4 4L19 7"/>',
  x: '<path d="M6 6 18 18M18 6 6 18"/>',
  logout: '<path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/><path d="m16 17 5-5-5-5"/><path d="M21 12H9"/>',
  back: '<path d="m14 6-6 6 6 6"/>',
  clock: '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
  pin: '<path d="M12 21s7-6.2 7-11a7 7 0 1 0-14 0c0 4.8 7 11 7 11z"/><circle cx="12" cy="10" r="2.5"/>',
  mail: '<rect x="3" y="5" width="18" height="14" rx="2"/><path d="m3 7 9 6 9-6"/>',
  shield: '<path d="M12 3 4 6v6c0 5 3.4 8.3 8 9 4.6-.7 8-4 8-9V6z"/>',
  plus: '<path d="M12 5v14M5 12h14"/>',
  search: '<circle cx="11" cy="11" r="7"/><path d="m20 20-3.5-3.5"/>',
  bolt: '<path d="M13 2 4 14h7l-1 8 9-12h-7z"/>',
  trophy: '<path d="M7 4h10v5a5 5 0 0 1-10 0z"/><path d="M7 6H4a3 3 0 0 0 3 3M17 6h3a3 3 0 0 1-3 3"/><path d="M12 14v3M9 20h6"/>',
  grid: '<rect x="3" y="3" width="7" height="7" rx="1.5"/><rect x="14" y="3" width="7" height="7" rx="1.5"/><rect x="3" y="14" width="7" height="7" rx="1.5"/><rect x="14" y="14" width="7" height="7" rx="1.5"/>',
  wrench: '<path d="M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z"/>',
  mic: '<path d="M12 1a3 3 0 0 0-3 3v8a3 3 0 0 0 6 0V4a3 3 0 0 0-3-3z"/><path d="M19 10v2a7 7 0 0 1-14 0v-2"/><path d="M12 19v4M8 23h8"/>',
  ball: '<circle cx="12" cy="12" r="9"/><path d="m12 7.5 3.2 2.3-1.2 3.7h-4l-1.2-3.7z"/><path d="M12 3v4.5M4.6 9.6l3.4 2.7M19.4 9.6l-3.4 2.7M7 20l1.9-3.5M17 20l-1.9-3.5"/>',
  smile: '<circle cx="12" cy="12" r="9"/><path d="M8.5 14a4.5 4.5 0 0 0 7 0"/><circle cx="9" cy="10" r=".8" fill="currentColor" stroke="none"/><circle cx="15" cy="10" r=".8" fill="currentColor" stroke="none"/>',
  building: '<rect x="4" y="3" width="16" height="18" rx="1.5"/><path d="M9 7h2M13 7h2M9 11h2M13 11h2M10 21v-4h4v4"/>',
  inbox: '<path d="M22 12h-6l-2 3h-4l-2-3H2"/><path d="M5.5 5h13l3.5 7v6a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2v-6z"/>',
  'check-circle': '<circle cx="12" cy="12" r="9"/><path d="m8.5 12.5 2.5 2.5 4.5-5"/>',
  cap: '<path d="M2 9.5 12 5l10 4.5-10 4.5z"/><path d="M6 11.5V16c0 1.6 2.7 3 6 3s6-1.4 6-3v-4.5"/><path d="M22 9.5V15"/>',
  school: '<path d="M3 21h18"/><path d="M5 21V9l7-5 7 5v12"/><path d="M9.5 21v-5.5h5V21"/><path d="M12 4V2"/>',
  alert: '<path d="M12 3 2.5 20h19z"/><path d="M12 10v4"/><circle cx="12" cy="17" r=".8" fill="currentColor" stroke="none"/>',
  star: '<path d="m12 3 2.7 5.5 6 .9-4.3 4.2 1 6-5.4-2.9-5.4 2.9 1-6L3.3 9.4l6-.9z"/>',
  'user-check': '<circle cx="9" cy="8" r="3.5"/><path d="M2 21a7 7 0 0 1 14 0"/><path d="m16.5 11.5 2 2 4-4"/>',
  menu: '<path d="M4 7h16M4 12h16M4 17h16"/>',
  eye: '<path d="M2 12s3.6-6.5 10-6.5S22 12 22 12s-3.6 6.5-10 6.5S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
  'eye-off': '<path d="M3 3l18 18"/><path d="M10.6 6.2A9.6 9.6 0 0 1 12 6c6.4 0 10 6 10 6a17.6 17.6 0 0 1-3.4 4.1M6.4 6.5A16.6 16.6 0 0 0 2 12s3.6 6.5 10 6.5a9.8 9.8 0 0 0 3.9-.8"/><path d="M9.9 9.9a3 3 0 0 0 4.2 4.2"/>'
};
const ic = (name, size = 18) =>
  `<svg width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">${ICONS[name] || ''}</svg>`;

function toast(msg, isErr) {
  const t = $('#toast');
  t.textContent = msg;
  t.className = 'show' + (isErr ? ' err' : '');
  clearTimeout(t._h);
  t._h = setTimeout(() => (t.className = ''), 3000);
}

function modal({ title, body, confirmText = 'Confirm', danger, onConfirm }) {
  const root = $('#modal-root');
  let done = false;
  root.innerHTML = `
    <div class="overlay">
      <div class="modal">
        <h3>${esc(title)}</h3>
        <div class="muted small">${body}</div>
        <div class="acts">
          <button class="btn btn-ghost" data-x>Cancel</button>
          <button class="btn ${danger ? 'btn-danger' : 'btn-primary'}" data-ok>${esc(confirmText)}</button>
        </div>
      </div>
    </div>`;
  const close = () => {
    if (done) return;
    done = true;
    document.removeEventListener('keydown', onKey);
    const ov = root.querySelector('.overlay');
    if (!ov) { root.innerHTML = ''; return; }
    ov.classList.add('closing');
    setTimeout(() => {
      const cur = root.querySelector('.overlay.closing');
      if (cur === ov) root.innerHTML = '';
    }, 180);
  };
  const onKey = e => { if (e.key === 'Escape') close(); };
  document.addEventListener('keydown', onKey);
  root.querySelector('[data-x]').onclick = close;
  root.querySelector('.overlay').onclick = e => e.target === e.currentTarget && close();
  root.querySelector('[data-ok]').onclick = async e => {
    e.target.disabled = true;
    try { await onConfirm(); close(); } catch (err) { e.target.disabled = false; toast(err.message, true); }
  };
}

const skeletonCards = n => Array.from({ length: n }, () => `
  <div class="skel"><div class="poster"></div><div class="inner">
    <div class="bar" style="width:75%"></div><div class="bar" style="width:50%"></div><div class="bar" style="width:35%"></div>
  </div></div>`).join('');

const emptyState = (icon, title, text, action = '') => `
  <div class="empty">
    <div class="ic">${icon}</div>
    <h3>${esc(title)}</h3>
    <p class="small">${esc(text)}</p>
    ${action}
  </div>`;

/* ------------------------------------------------------- premium helpers */
window.pwToggle = id => {
  const i = document.getElementById(id);
  if (!i) return;
  const shown = i.type === 'text';
  i.type = shown ? 'password' : 'text';
  const b = document.getElementById(id + '-eye');
  if (b) b.innerHTML = ic(shown ? 'eye' : 'eye-off', 17);
};
window.toggleNav = () => document.body.classList.toggle('nav-open');
function notFound() {
  const dest = !S.token ? 'home'
    : (S.role === 'SuperAdmin' || S.role === 'Admin' || S.role === 'Focal') ? 'overview' : 'home';
  const label = dest === 'overview' ? 'Dashboard' : S.token ? 'Home' : 'Log in';
  app.innerHTML = `<div class="narrow"><div class="empty nf">
    <div class="ic">${ic('search', 30)}</div>
    <h3>Page not found</h3>
    <p class="small">That page doesn't exist — the link may be old or mistyped.</p>
    <div class="btn-row" style="justify-content:center;margin-top:16px">
      <button class="btn btn-primary" onclick="go('${dest}')">${label}</button>
    </div></div></div>`;
}

/* --------------------------------------------------------------- router */
function go(route) {
  S.route = route;
  location.hash = route;
  document.body.classList.remove('nav-open');
  window.scrollTo({ top: 0 });
  render();
}
window.addEventListener('hashchange', () => {
  const r = location.hash.replace('#', '') || 'home';
  if (r !== S.route) { S.route = r; render(); }
});

/* ---------------------------------------------------------------- render */
async function render() {
  try {
    // 1. Pending student (no token) — dedicated screen
    if (S.pendingEmail && !S.token) return await renderPending();

    // 2. Not logged in
    if (!S.token) {
      if (S.route === 'signup') return renderSignup();
      if (S.route === 'register-uni') return await renderRegisterUni();
      if (['', 'home', 'login'].includes(S.route)) return renderLogin();
      return notFound();
    }

    // 3. Logged in
    if (S.role === 'SuperAdmin') return await renderAdmin('super');
    if (S.role === 'Admin' || S.role === 'Focal') return await renderAdmin('admin');
    if (S.route.startsWith('event-')) {
      const eventId = Number(S.route.slice(6));
      if (Number.isFinite(eventId) && eventId > 0) return await openEvent(eventId);
      return notFound();
    }
    return await renderStudent();
  } catch (e) {
    // Nothing fails silently any more — the user always sees what broke.
    console.error('Render failed:', e);
    app.innerHTML = `<div class="narrow"><div class="empty" style="margin-top:70px">
      <div class="ic">${ic('alert', 30)}</div>
      <h3>Something went wrong</h3>
      <p class="small">${esc(e.message || 'Unexpected error')}</p>
      <div class="btn-row" style="justify-content:center;margin-top:16px">
        <button class="btn btn-primary" onclick="render()">Try again</button>
        <button class="btn btn-ghost" onclick="logout()">Log out</button>
      </div></div></div>`;
  }
}

/* ================================================== REGISTER UNIVERSITY */
async function renderRegisterUni() {
  const authPane = `
    <div class="auth-head">
      <div class="brand">
        <span class="logo"><span class="mark">E</span><span class="word">Event<span>Flow</span></span></span>
      </div>
      <div>
        <h1>Register your university</h1>
        <p class="muted">Your campus. Your students. Your events.</p>
      </div>
    </div>
    <div id="err"></div>
    <div class="field"><label>University name</label>
      <input class="input" id="ru-name" placeholder="Beacon Light University" autocomplete="organization"></div>
    <div class="field"><label>Your name</label>
      <input class="input" id="ru-admin" placeholder="Dr. Ayesha Khan" autocomplete="name"></div>
    <div class="field"><label>Your official email</label>
      <input class="input" id="ru-email" type="email" placeholder="registrar@beaconlight.edu" autocomplete="email"></div>
    <div class="field"><label>University email domain</label>
      <input class="input" id="ru-domain" placeholder="beaconlight.edu"></div>
    <div class="field"><label>Choose a password</label>
      <div class="pw-wrap">
        <input class="input" id="ru-pass" type="password" placeholder="Minimum 8 characters" autocomplete="new-password">
        <button type="button" class="pw-eye" id="ru-pass-eye" onclick="pwToggle('ru-pass')" aria-label="Show password">${ic('eye', 17)}</button>
      </div></div>
    <button class="btn btn-primary btn-block" id="ru-go">Submit registration request</button>
    <p class="small muted mt" style="text-align:center">
      The super admin reviews your request. Once approved, you log in with your email and this password and start enrolling students.
    </p>
    <p class="small muted mt" style="text-align:center">Already have an account?
      <button class="link" onclick="location.hash='login';render()">Login</button></p>`;
  app.innerHTML = authShell(1, authPane);
  $('#ru-go').onclick = async () => {
    const g = id => $('#' + id).value.trim();
    const err = $('#err'); const btn = $('#ru-go');
    const name = g('ru-name'), adminName = g('ru-admin');
    const email = g('ru-email').toLowerCase(), domain = g('ru-domain').toLowerCase().replace(/^@/, '');
    const password = $('#ru-pass').value;
    if (!name || !adminName || !email || !domain || password.length < 8)
      { err.innerHTML = '<div class="err">Fill every field — password needs at least 8 characters.</div>'; return; }
    btn.disabled = true; btn.classList.add('busy'); btn.textContent = 'Submitting…';
    try {
      const r = await api('auth/register-university', { university: name, name: adminName, email, emailDomain: domain, password });
      modal({
        title: 'Request submitted',
        body: `<p>${esc(r.message)}</p>`,
        confirmText: 'Back to login',
        onConfirm: async () => { location.hash = 'login'; await render(); }
      });
    } catch (e) {
      err.innerHTML = `<div class="err">${esc(e.message)}</div>`;
      btn.disabled = false; btn.classList.remove('busy'); btn.textContent = 'Submit registration request';
    }
  };
}

/* ================================================================ LOGIN */
function authShell(step, pane) {
  return `
  <div class="auth">
    <div class="hero">
      <svg class="hero-waves" viewBox="0 0 600 150" preserveAspectRatio="none" aria-hidden="true">
        <path d="M0 78 C120 38 220 118 340 78 S540 38 660 78"/>
        <path d="M0 108 C140 68 240 148 360 108 S560 68 680 108"/>
        <path d="M0 48 C100 18 200 88 320 48 S520 8 640 48"/>
      </svg>
      <i class="spark s1"></i><i class="spark s2"></i><i class="spark s3"></i><i class="spark s4"></i><i class="spark s5"></i>
      <div class="brand" style="color:#fff">
        <div class="brand-mark" style="background:rgba(238,242,255,.18);border:1px solid rgba(255,255,255,.25)">E</div>
        <div>
          <div style="font-family:Poppins;font-weight:700;font-size:18px">EventFlow</div>
          <div class="brand-sub" style="color:#AFC0FF">Your university. Your events. Your community.</div>
        </div>
      </div>
      <div>
        <h1 style="font-size:34px">Every campus moment,<br>in one place.</h1>
        <p style="color:#C7D2FE;max-width:420px">Discover workshops, competitions and fests at your university — register in seconds and keep your pass in your pocket.</p>
        <ul class="hero-list">
          <li><span class="hero-num">1</span><div><b>Create your account</b><br>Name, university email, registration number.</div></li>
          <li><span class="hero-num">2</span><div><b>We detect your university</b><br>The moment you type your campus email.</div></li>
          <li><span class="hero-num">3</span><div><b>Admin approves you</b><br>One tap from your university admin and you are in.</div></li>
        </ul>
      </div>
      <div class="small" style="color:#8FA3E8">Trusted by students across Air University, NUST and LUMS.</div>
    </div>
    <div class="pane">
      <div class="auth-card">
        <div class="steps">
          <div class="step ${step >= 1 ? 'on' : ''}"></div>
          <div class="step ${step >= 2 ? 'on' : ''}"></div>
        </div>
        ${pane}
      </div>
    </div>
  </div>`;
}

function renderLogin() {
  app.innerHTML = authShell(0, `
    <div class="brand"><div class="brand-mark">E</div> EventFlow</div>
    <h1>Welcome back</h1>
    <p class="muted mb">Log in to your university's events.</p>
    <div id="err"></div>
    <div class="field"><label>University email</label>
      <input class="input" id="email" type="email" placeholder="student@au.edu.pk" autocomplete="email"></div>
    <div class="field"><label>Password</label>
      <div class="pw-wrap">
        <input class="input" id="password" type="password" placeholder="••••••••" autocomplete="current-password">
        <button type="button" class="pw-eye" id="password-eye" onclick="pwToggle('password')" aria-label="Show password">${ic('eye', 17)}</button>
      </div></div>
    <button class="btn btn-primary btn-block" id="go">Log in</button>
    <p class="small muted mt" style="text-align:center">New here?
      <button class="link" onclick="location.hash='signup';render()">Create an account</button>
      <span class="muted"> · </span>
      <button class="link" onclick="location.hash='register-uni';render()">Register your university</button></p>
    <details class="demo">
      <summary>Demo accounts</summary>
      <div class="demo-body">
        <div class="small"><b>Super admin</b> · super@eventflow.local · ChangeMe123!</div>
        <div class="small"><b>University admin</b> · admin@au.edu.pk · Organizer123</div>
        <div class="small"><b>Student</b> · sign up with any @au.edu.pk address</div>
        <div class="small muted mt-s">Log in as the super admin to create a university — its admin credentials are allotted to you.</div>
      </div>
    </details>`);

  const err = $('#err');
  $('#go').onclick = async () => {
    err.innerHTML = '';
    const btn = $('#go'); btn.disabled = true; btn.classList.add('busy'); btn.textContent = 'Logging in…';
    try {
      const r = await api('auth/login', { email: $('#email').value, password: $('#password').value });
      if (r.status === 'Pending') {
        sessionStorage.setItem('ef_pending', $('#email').value.trim().toLowerCase());
        S.pendingEmail = $('#email').value.trim().toLowerCase();
        return renderPending();
      }
      if (r.status === 'Rejected') {
        setSession({ token: '', role: '', name: r.name, email: r.email, university: r.university || '' });
        return renderRejected(r);
      }
      sessionStorage.removeItem('ef_pending'); S.pendingEmail = '';
      setSession({ token: r.token, role: r.role, name: r.name, email: r.email, university: r.university || '' });
      toast(`Welcome back, ${(r.name || 'there').split(' ')[0]}!`);
      go('home');
    } catch (e) {
      console.error('Login failed:', e);
      err.innerHTML = `<div class="err">${esc(e.message)}</div>`;
    } finally {
      btn.disabled = false; btn.classList.remove('busy'); btn.textContent = 'Log in';
    }
  };
  $('#password').addEventListener('keydown', e => e.key === 'Enter' && $('#go').click());
}

function renderRejected(r) {
  app.innerHTML = authShell(0, `
    <div class="doc-illo">
      <svg viewBox="0 0 24 24" fill="none" stroke="#DC2626" stroke-width="1.6" stroke-linecap="round"><path d="M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8z"/><path d="M14 3v5h5"/><path d="m9.5 13.5 5 5m0-5-5 5"/></svg>
      <div class="clock" style="background:var(--red)">${ic('x', 20)}</div>
    </div>
    <h1 style="text-align:center">Request declined</h1>
    <p class="muted" style="text-align:center">Your university administrator could not approve this account.</p>
    <div class="card mt">
      <div class="small muted">Reason</div>
      <div style="font-weight:600;color:var(--navy)">${esc(r.reason || 'No reason given')}</div>
      <div class="small muted mt">University · ${esc(r.university || '—')}</div>
    </div>
    <div class="btn-row mt">
      <button class="btn btn-ghost btn-block" onclick="clearSession();location.hash='login';render()">Back to login</button>
    </div>
    <p class="small muted mt" style="text-align:center">Believe this is a mistake? Contact your university admin.</p>`);
}

/* ============================================================== SIGNUP */
const signupDraft = { step: 1, name: '', email: '', regNo: '', password: '', confirm: '', universityId: 0, university: '', campus: '', domain: '', department: '', program: '' };

function renderSignup() {
  signupDraft.step = signupDraft.step || 1;
  signupDraft.step === 1 ? renderSignupStep1() : renderSignupStep2();
}

function renderSignupStep1() {
  const d = signupDraft;
  app.innerHTML = authShell(1, `
    <div class="brand"><div class="brand-mark">E</div> EventFlow</div>
    <h1>Join your university community.</h1>
    <p class="muted mb">Two quick steps — then your admin takes it from there.</p>
    <div id="err"></div>
    <div class="field"><label>Full name</label>
      <input class="input" id="name" placeholder="Ayesha Khan" value="${esc(d.name)}" autocomplete="name"></div>
    <div class="field"><label>University email</label>
      <input class="input" id="email" type="email" placeholder="student@au.edu.pk" value="${esc(d.email)}" autocomplete="email">
      <span class="hint">We use this to detect your university.</span></div>
    <div class="field"><label>Student registration number</label>
      <input class="input" id="regNo" placeholder="2023-FAIET-0142" value="${esc(d.regNo)}"></div>
    <div class="form-row">
      <div class="field"><label>Password</label>
        <div class="pw-wrap">
          <input class="input" id="password" type="password" placeholder="8+ characters" value="${esc(d.password)}" autocomplete="new-password">
          <button type="button" class="pw-eye" id="password-eye" onclick="pwToggle('password')" aria-label="Show password">${ic('eye', 17)}</button>
        </div></div>
      <div class="field"><label>Confirm password</label>
        <div class="pw-wrap">
          <input class="input" id="confirm" type="password" placeholder="Repeat it" value="${esc(d.confirm)}" autocomplete="new-password">
          <button type="button" class="pw-eye" id="confirm-eye" onclick="pwToggle('confirm')" aria-label="Show password">${ic('eye', 17)}</button>
        </div></div>
    </div>
    <button class="btn btn-primary btn-block" id="next">Continue ${ic('back', 16).replace('m14 6-6 6 6 6', 'm10 6 6 6-6 6')}</button>
    <p class="small muted mt" style="text-align:center">Already have an account?
      <button class="link" onclick="location.hash='login';render()">Log in</button></p>`);

  $('#next').onclick = async () => {
    const d = signupDraft;
    d.name = $('#name').value.trim(); d.email = $('#email').value.trim().toLowerCase();
    d.regNo = $('#regNo').value.trim(); d.password = $('#password').value; d.confirm = $('#confirm').value;
    const err = $('#err');
    if (!d.name) return (err.innerHTML = '<div class="err">Enter your full name.</div>');
    if (!/^[^@\s]+@[^@\s]+\.[a-z]{2,}$/i.test(d.email)) return (err.innerHTML = '<div class="err">Enter a valid university email.</div>');
    if (!d.regNo) return (err.innerHTML = '<div class="err">Enter your registration number.</div>');
    if (d.password.length < 8) return (err.innerHTML = '<div class="err">Password needs 8 or more characters.</div>');
    if (d.password !== d.confirm) return (err.innerHTML = '<div class="err">Passwords do not match.</div>');

    const btn = $('#next'); btn.disabled = true; btn.classList.add('busy'); btn.textContent = 'Checking your university…';
    try {
      const r = await api('auth/lookup?email=' + encodeURIComponent(d.email));
      d.domain = r.domain || d.domain;
      if (!r.identified) {
        btn.disabled = false; btn.classList.remove('busy'); btn.innerHTML = 'Continue →';
        return (err.innerHTML = `<div class="err">We could not find a university for <b>${esc(d.domain)}</b>. Use your official campus email, or ask your admin to add the domain.</div>`);
      }
      d.universityId = r.universityId; d.university = r.university; d.campus = r.campus; d.domain = r.domain;
      d.step = 2;
      renderSignupStep2();
    } catch (e) {
      btn.disabled = false; btn.classList.remove('busy'); btn.innerHTML = 'Continue →';
      err.innerHTML = `<div class="err">${esc(e.message)}</div>`;
    }
  };
}

function renderSignupStep2() {
  const d = signupDraft;
  const initialsLogo = initials(d.university);
  app.innerHTML = authShell(2, `
    <div class="brand"><div class="brand-mark">E</div> EventFlow</div>
    <h1>University identified</h1>
    <p class="muted mb">Your university has been detected from your email address.</p>

    <div class="uni-card">
      <div class="uni-logo">${esc(initialsLogo)}</div>
      <div style="flex:1">
        <div style="font-family:Poppins;font-weight:600;font-size:17px;color:var(--navy)">${esc(d.university)}</div>
        <div class="small muted">${esc(d.campus || 'Main campus')}</div>
        <div class="match mt-s">${ic('check', 13)} University matched · @${esc(d.domain)}</div>
      </div>
    </div>

    <div id="err"></div>
    <div class="form-row">
      <div class="field"><label>Department</label>
        <select class="input" id="department">
          <option value="">Select department</option>
          ${DEPARTMENTS.map(x => `<option ${d.department === x ? 'selected' : ''}>${x}</option>`).join('')}
        </select></div>
      <div class="field"><label>Degree program</label>
        <select class="input" id="program">
          <option value="">Select program</option>
          ${PROGRAMS.map(x => `<option ${d.program === x ? 'selected' : ''}>${x}</option>`).join('')}
        </select></div>
    </div>

    <div class="card tight" style="background:var(--lavender);border-color:#c7d2fe;margin-bottom:16px">
      <div class="small"><b>${esc(d.name)}</b> · ${esc(d.email)}</div>
      <div class="small muted">Registration number ${esc(d.regNo)}</div>
    </div>

    <button class="btn btn-primary btn-block" id="submit">Submit registration request</button>
    <div class="btn-row mt-s">
      <button class="btn btn-ghost btn-block" id="back">Back</button>
    </div>
    <p class="small muted mt" style="text-align:center">Your account stays in <b>Pending</b> until a university admin approves it.</p>`);

  $('#back').onclick = () => { signupDraft.step = 1; renderSignupStep1(); };
  $('#submit').onclick = async () => {
    const d = signupDraft;
    d.department = $('#department').value; d.program = $('#program').value;
    const btn = $('#submit'); btn.disabled = true; btn.classList.add('busy'); btn.textContent = 'Submitting…';
    try {
      const r = await api('auth/signup', {
        name: d.name, email: d.email, password: d.password, universityId: d.universityId,
        regNo: d.regNo, department: d.department, program: d.program, inviteCode: ''
      });
      sessionStorage.setItem('ef_pending', d.email);
      S.pendingEmail = d.email;
      signupDraft.step = 1;
      Object.assign(signupDraft, { name: '', email: '', regNo: '', password: '', confirm: '', universityId: 0, university: '', campus: '', domain: '', department: '', program: '' });
      renderPending(r);
    } catch (e) {
      btn.disabled = false; btn.classList.remove('busy'); btn.textContent = 'Submit registration request';
      $('#err').innerHTML = `<div class="err">${esc(e.message)}</div>`;
    }
  };
}

/* ============================================================== PENDING */
async function renderPending(seedData) {
  const email = S.pendingEmail;
  let info = seedData || { university: '', createdAt: Date.now(), status: 'Pending' };
  if (!seedData) {
    try { info = await api('auth/status', { email }); } catch { /* keep defaults */ }
  }
  const created = info.createdAt ? fmtDay(info.createdAt) : fmtDay(Date.now());

  app.innerHTML = authShell(2, `
    <div class="pending-wrap">
      <div class="doc-illo">
        <svg viewBox="0 0 24 24" fill="none" stroke="#172554" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round">
          <path d="M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8z"/>
          <path d="M14 3v5h5"/><path d="M9 13h6M9 17h4"/>
        </svg>
        <div class="clock">${ic('clock', 22)}</div>
      </div>

      <h1>You're almost in!</h1>
      <p class="muted">Your account request has been sent to your university administrator.</p>

      <div class="card mt" style="text-align:left">
        <div class="between">
          <div>
            <div class="tiny muted" style="text-transform:uppercase;letter-spacing:.06em">University</div>
            <div style="font-weight:600;color:var(--navy)">${esc(info.university || 'Your university')}</div>
          </div>
          <span class="pill pending"><span class="d"></span> Pending</span>
        </div>
        <div class="mt-s small muted">Submitted ${esc(created)}</div>
        <div class="small muted">Student · ${esc(email)}</div>
      </div>

      <div class="card mt" style="text-align:left">
        <div class="tiny muted" style="text-transform:uppercase;letter-spacing:.06em;margin-bottom:12px">Registration progress</div>
        <ul class="progress-list" style="margin-top:0">
          <li><span class="tick done">${ic('check', 14)}</span><div><div class="t">Account created</div><div class="s">Completed</div></div></li>
          <li><span class="tick now"></span><div><div class="t">Admin reviewing request</div><div class="s">In progress — usually within a day</div></div></li>
          <li><span class="tick">3</span><div><div class="t">Account approved</div><div class="s">Waiting</div></div></li>
        </ul>
      </div>

      <div class="btn-row mt" style="justify-content:center">
        <button class="btn btn-blue" id="check">Check status</button>
        <button class="btn btn-ghost" id="back">Back to login</button>
      </div>
      <p class="small muted mt" id="poll-note">Checking for updates…</p>
    </div>`);

  $('#back').onclick = () => { sessionStorage.removeItem('ef_pending'); S.pendingEmail = ''; go('login'); };

  let timer;
  const check = async silent => {
    try {
      const r = await api('auth/status', { email });
      $('#poll-note').textContent = r.status === 'Pending'
        ? 'Still waiting for your administrator.'
        : '';
      if (r.status === 'Approved' && !silent) {
        clearInterval(timer);
        toast('Your account was approved! Logging you in…');
        const lr = await api('auth/login', { email, password: sessionStorage.getItem('ef_pw') || '' });
        if (lr.token) {
          sessionStorage.removeItem('ef_pending');
          setSession({ token: lr.token, role: lr.role, name: lr.name, email: lr.email, university: lr.university || '' });
          return go('home');
        }
      }
      if (r.status === 'Rejected' && !silent) {
        clearInterval(timer);
        sessionStorage.removeItem('ef_pending');
        S.pendingEmail = '';
        return renderRejected({ reason: r.reason, university: r.university });
      }
      if (r.status === 'Approved' && silent) {
        clearInterval(timer);
        $('#poll-note').innerHTML = '<b style="color:var(--green)">Approved! Enter your password to continue.</b>';
        showPasswordGate();
      }
    } catch { /* transient */ }
  };

  $('#check').onclick = () => check(false);
  timer = setInterval(() => check(true), 6000);
  check(true);

  function showPasswordGate() {
    const note = $('#poll-note');
    if ($('#pw-gate')) return;
    const wrap = document.createElement('div');
    wrap.id = 'pw-gate';
    wrap.className = 'card mt';
    wrap.innerHTML = `
      <div class="field"><label>Enter your password to open EventFlow</label>
        <input class="input" id="pw" type="password" placeholder="Password" autocomplete="current-password"></div>
      <button class="btn btn-primary btn-block" id="open">Open EventFlow</button>`;
    note.after(wrap);
    $('#open').onclick = async () => {
      const btn = $('#open'); btn.disabled = true; btn.textContent = 'Opening…';
      try {
        const r = await api('auth/login', { email, password: $('#pw').value });
        if (!r.token) throw new Error('Still waiting for approval.');
        sessionStorage.removeItem('ef_pending');
        setSession({ token: r.token, role: r.role, name: r.name, email: r.email, university: r.university || '' });
        go('home');
      } catch (e) {
        btn.disabled = false; btn.textContent = 'Open EventFlow';
        toast(e.message, true);
      }
    };
  }
}

/* ========================================================== STUDENT APP */
const studentTabs = [
  { id: 'home', label: 'Home', icon: 'home' },
  { id: 'explore', label: 'Explore', icon: 'explore' },
  { id: 'myevents', label: 'My Events', icon: 'ticket' },
  { id: 'alerts', label: 'Alerts', icon: 'bell' },
  { id: 'profile', label: 'Profile', icon: 'user' }
];

function studentShell(active, body) {
  const unread = S._unread || 0;
  return `
  <div class="shell">
    <div class="topbar"><div class="topbar-in">
      <div class="brand" onclick="go('home')">
        <div class="brand-mark">E</div>
        <div>EventFlow<div class="brand-sub">${esc(S.university || 'Your university')}</div></div>
      </div>
      <nav>${studentTabs.map(t => `<button class="${t.id === active ? 'on' : ''}" onclick="go('${t.id}')">${t.label}</button>`).join('')}</nav>
      <div class="spacer"></div>
      <button class="bell" onclick="go('alerts')" title="Alerts">${ic('bell', 19)}${unread ? `<span class="dot">${unread}</span>` : ''}</button>
      <div class="who"><div class="avatar">${esc(initials(S.name))}</div></div>
    </div></div>
    <main>${body}</main>
    <nav class="bottomnav">
      ${studentTabs.map(t => `<button class="${t.id === active ? 'on' : ''}" onclick="go('${t.id}')">${ic(t.icon, 20)}<span>${t.label}</span></button>`).join('')}
    </nav>
    <div class="footer">EventFlow · ${esc(S.university || '')} · Your university. Your events. Your community.</div>
  </div>`;
}

async function renderStudent() {
  const tab = ['home', 'explore', 'myevents', 'alerts', 'profile'].includes(S.route) ? S.route : null;
  if (tab === null) return notFound();
  if (tab === 'home') return studentHome();
  if (tab === 'explore') return studentExplore();
  if (tab === 'myevents') return studentMyEvents();
  if (tab === 'alerts') return studentAlerts();
  return studentProfile();
}

async function loadEvents() {
  const list = await api('events');
  S._events = list;
  return list;
}

function eventCard(e) {
  const d = D(e.start);
  const full = e.registered >= e.limit;
  return `
  <article class="ev" onclick="openEvent(${e.id})">
    <div class="poster" style="background:${grad(e)}">
      <span class="cat-tag">${esc(e.category || 'Event')}</span>
      <div class="date-badge"><b>${String(d.getDate()).padStart(2, '0')}</b><span>${d.toLocaleDateString(undefined, { month: 'short' })}</span></div>
      <div class="small" style="color:#C7D2FE;position:relative">${esc(fmtTime(e.start))} · ${esc(e.venue)}</div>
    </div>
    <div class="body">
      <h3>${esc(e.title)}</h3>
      <div class="line">${ic('pin', 14)} ${esc(e.venue)}</div>
      <div class="line">${ic('users', 14)} ${e.registered}/${e.limit} registered</div>
      <div class="foot">
        <span class="fee">${isFree(e) ? 'Free' : money(feeOf(e))}</span>
        <span class="seats">${full ? '<b style="color:var(--red)">Full</b>' : `<b>${e.limit - e.registered}</b> seats left`}</span>
      </div>
    </div>
  </article>`;
}

async function studentHome() {
  app.innerHTML = studentShell('home', `<div class="grid g3">${skeletonCards(3)}</div>`);
  const events = await loadEvents();
  const me = await api('me');
  S._unread = (me.notifications || []).length;
  const hour = new Date().getHours();
  const greet = hour < 12 ? 'Good morning' : hour < 17 ? 'Good afternoon' : 'Good evening';

  const featList = events.slice(0, Math.min(4, events.length));
  S._featCount = featList.length;
  const fi = featList.length ? (S._featIdx || 0) % featList.length : 0;
  const featured = featList[fi];
  const rest = events.filter(e => !featured || e.id !== featured.id);
  const filtered = S.category === 'All' ? rest : rest.filter(e => (e.category || '') === S.category);
  const myCats = new Set((me.registrations || []).map(r => {
    const ev = events.find(x => x.id === r.eventId);
    return ev && ev.category;
  }).filter(Boolean));
  const rec = events
    .filter(e => (!myCats.size || myCats.has(e.category)) && (!featured || e.id !== featured.id))
    .sort((a, b) => (b.registered || 0) - (a.registered || 0)).slice(0, 3);
  const recent = [...events]
    .filter(e => !featured || e.id !== featured.id)
    .sort((a, b) => b.id - a.id).slice(0, 3);

  app.innerHTML = studentShell('home', `
    <div class="between">
      <div class="greet">
        <div>
          <h1>${greet}, ${esc((S.name || 'Student').split(' ')[0])}!</h1>
          <p class="muted">Here is what is happening on campus this week.</p>
        </div>
      </div>
      <div class="uni"><div class="uni-logo">${esc(initials(S.university))}</div>${esc(S.university || '')}</div>
    </div>

    <div class="searchbar">
      ${ic('search', 18)}
      <input class="input" id="q" placeholder="Find events, competitions and workshops…" value="${esc(S.query)}">
    </div>

    ${featured ? `
    <div class="section-head"><h2>Featured</h2><span class="small muted">${fi + 1} of ${featList.length}</span></div>
    <div class="feat-wrap">
      <div class="featured ${gradClass(featured.category)}" onclick="openEvent(${featured.id})">
        <div class="glow" style="width:340px;height:340px;right:-90px;top:-140px;background:rgba(238,242,255,.16)"></div>
        <div class="glow" style="width:220px;height:220px;left:-70px;bottom:-110px;background:rgba(129,140,248,.4)"></div>
        <span class="tag">${ic('star', 13)} Featured · ${esc(featured.category || 'Event')}</span>
        <h2 style="font-size:27px">${esc(featured.title)}</h2>
        <div class="meta">
          <span>${ic('calendar', 15)} ${esc(fmtDay(featured.start))}</span>
          <span>${ic('pin', 15)} ${esc(featured.venue)}</span>
          <span>${ic('users', 15)} ${featured.registered}/${featured.limit} registered</span>
          <span>${featured.registered >= featured.limit ? '<b style="color:#FCA5A5">Full</b>' : '<b style="color:#6EE7B7">' + (featured.limit - featured.registered) + ' seats left</b>'}</span>
        </div>
        <button class="btn">Explore event →</button>
      </div>
      ${featList.length > 1 ? `
      <div class="feat-nav">
        <div class="feat-dots">${featList.map((_, i) => `<i class="${i === fi ? 'on' : ''}" onclick="featGo(${i})" aria-label="Featured ${i + 1}"></i>`).join('')}</div>
        <button onclick="featMove(-1)" aria-label="Previous featured">${ic('back', 16)}</button>
        <button onclick="featMove(1)" aria-label="Next featured" style="transform:scaleX(-1)">${ic('back', 16)}</button>
      </div>` : ''}
    </div>` : ''}

    <div class="section-head"><h2>Browse categories</h2></div>
    <div class="cats">
      ${CATS.map(c => `
        <div class="cat ${gradClass(c.name)} ${S.category === c.name ? 'on' : ''}" onclick="setCategory('${c.name}')">
          <div class="ci">${ic(c.icon, 17)}</div><span>${c.name}</span>
        </div>`).join('')}
    </div>

    <div class="section-head">
      <h2>${S.category === 'All' ? 'Upcoming events' : esc(S.category)}</h2>
      <button class="link" onclick="go('explore')">See all →</button>
    </div>
    ${filtered.length
      ? `<div class="hscroll">${filtered.map(eventCard).join('')}</div>`
      : emptyState(ic('inbox', 30), 'Nothing in this category yet', 'Try another category — new events are added every week.')}

    ${rec.length ? `
    <div class="section-head"><h2>Recommended</h2>
      <span class="small muted">${myCats.size ? 'Matches categories you register for' : 'Popular on your campus'}</span></div>
    <div class="grid g3">${rec.map(eventCard).join('')}</div>` : ''}

    ${recent.length ? `
    <div class="section-head"><h2>Recently added</h2>
      <button class="link" onclick="go('explore')">See all →</button></div>
    <div class="grid g3">${recent.map(eventCard).join('')}</div>` : ''}
  `);

  $('#q').addEventListener('input', e => {
    S.query = e.target.value;
    if (S.route !== 'explore') { go('explore'); setTimeout(() => { const i = $('#q'); if (i) { i.focus(); i.setSelectionRange(i.value.length, i.value.length); } }, 30); }
  });
}

function setCategory(c) { S.category = c; render(); }

async function studentExplore() {
  app.innerHTML = studentShell('explore', `<div class="grid g3">${skeletonCards(6)}</div>`);
  const events = S._events || await loadEvents();
  const q = S.query.trim().toLowerCase();
  const now = new Date();
  const t0 = new Date(now); t0.setHours(0, 0, 0, 0);
  const whenOk =
    S.when === 'today' ? e => D(e.start).toDateString() === now.toDateString()
    : S.when === 'week' ? e => { const d = D(e.start); return d >= t0 && d < t0.getTime() + 7 * 864e5; }
    : S.when === 'month' ? e => { const d = D(e.start); return d.getFullYear() === now.getFullYear() && d.getMonth() === now.getMonth(); }
    : () => true;
  const list = events
    .filter(e => S.category === 'All' || (e.category || '') === S.category)
    .filter(whenOk)
    .filter(e => !q || [e.title, e.venue, e.department, e.description, e.category].join(' ').toLowerCase().includes(q));

  app.innerHTML = studentShell('explore', `
    <h1>Explore</h1>
    <p class="muted">Everything published at ${esc(S.university || 'your university')}.</p>
    <div class="searchbar">${ic('search', 18)}
      <input class="input" id="q" placeholder="Find events, competitions and workshops…" value="${esc(S.query)}"></div>
    <div class="toolbar">
      <div class="filters">
        ${[['any', 'Any date'], ['today', 'Today'], ['week', 'This week'], ['month', 'This month']]
          .map(([k, l]) => `<button class="${S.when === k ? 'on' : ''}" onclick="setWhen('${k}')">${l}</button>`).join('')}
      </div>
      <div class="viewtoggle" role="group" aria-label="View">
        <button class="${S.view !== 'list' ? 'on' : ''}" onclick="setView('grid')" title="Grid view">${ic('grid', 16)}</button>
        <button class="${S.view === 'list' ? 'on' : ''}" onclick="setView('list')" title="List view">${ic('menu', 16)}</button>
      </div>
    </div>
    ${(S.query || S.category !== 'All' || S.when !== 'any') ? `
    <div class="activechips">
      ${S.query ? `<span class="fchip">“${esc(S.query)}” <button onclick="clearOne('query')" aria-label="Clear search">${ic('x', 11)}</button></span>` : ''}
      ${S.category !== 'All' ? `<span class="fchip">${esc(S.category)} <button onclick="clearOne('category')" aria-label="Clear category">${ic('x', 11)}</button></span>` : ''}
      ${S.when !== 'any' ? `<span class="fchip">${S.when === 'today' ? 'Today' : S.when === 'week' ? 'This week' : 'This month'} <button onclick="clearOne('when')" aria-label="Clear date filter">${ic('x', 11)}</button></span>` : ''}
    </div>` : ''}
    <div class="cats" style="margin-bottom:6px">
      ${CATS.map(c => `<div class="cat ${gradClass(c.name)} ${S.category === c.name ? 'on' : ''}" onclick="setCategory('${c.name}')"><div class="ci">${ic(c.icon, 17)}</div><span>${c.name}</span></div>`).join('')}
    </div>
    <div class="section-head"><h2>${list.length} event${list.length === 1 ? '' : 's'}</h2>
      ${S.query || S.category !== 'All' ? `<button class="link" onclick="clearFilters()">Clear filters</button>` : ''}</div>
    ${list.length ? `<div class="grid g3 ${S.view === 'list' ? 'listview' : ''}">${list.map(eventCard).join('')}</div>`
      : emptyState(ic('search', 30), 'No events match', 'Try a different search or clear the filters.', `<button class="btn btn-soft mt" onclick="clearFilters()">Clear filters</button>`)}`);

  const input = $('#q');
  input.addEventListener('input', e => {
    S.query = e.target.value;
    clearTimeout(input._t);
    input._t = setTimeout(() => { render(); const i = $('#q'); if (i) { i.focus(); i.setSelectionRange(i.value.length, i.value.length); } }, 260);
  });
  input.focus();
  input.setSelectionRange(input.value.length, input.value.length);
}
function clearFilters() { S.query = ''; S.category = 'All'; S.when = 'any'; render(); }
window.clearOne = k => {
  if (k === 'query') S.query = '';
  if (k === 'category') S.category = 'All';
  if (k === 'when') S.when = 'any';
  render();
};
window.setView = v => { S.view = v; render(); };
window.setWhen = w => { S.when = w; render(); };
window.featMove = d => {
  const n = S._featCount || 1;
  S._featIdx = (((S._featIdx || 0) + d) % n + n) % n;
  render();
};
window.featGo = i => { S._featIdx = i; render(); };

async function openEvent(id) {
  S.route = 'event-' + id;
  location.hash = 'event-' + id;
  app.innerHTML = `<div class="shell"><main><div class="skel" style="height:260px"></div></main></div>`;
  const events = S._events || await loadEvents();
  const e = events.find(x => x.id === id);
  if (!e) return go('explore');
  let comps = [];
  try { comps = await api(`events/${id}/competitions`); } catch { comps = []; }
  let mine = { registrations: [], teams: [] };
  try { mine = await api('me'); } catch { /* ignore */ }
  const registered = (mine.registrations || []).some(r => r.eventId === id && !r.cancelled);
  const full = e.registered >= e.limit;
  const closed = new Date(e.deadline) < Date.now();
  const pct = Math.min(100, Math.round((e.registered / e.limit) * 100));

  app.innerHTML = studentShell('explore', `
    <button class="link" onclick="go('explore')" style="display:flex;align-items:center;gap:4px;margin-bottom:14px">${ic('back', 15)} Back to events</button>

    <div class="detail-hero ${gradClass(e.category)}">
      <div class="glow" style="position:absolute;width:300px;height:300px;right:-80px;top:-120px;border-radius:50%;background:rgba(238,242,255,.14)"></div>
      <span class="pill neutral" style="background:rgba(238,242,255,.2);color:#fff;position:relative">${esc(e.category || 'Event')}</span>
      <h1 style="margin-top:12px">${esc(e.title)}</h1>
      <div class="meta">
        <span>${ic('calendar', 15)} ${esc(fmtDay(e.start))}${sameDay(e.start, e.end) ? '' : ' → ' + fmtDate(e.end)}</span>
        <span>${ic('clock', 15)} ${esc(fmtTime(e.start))} – ${esc(fmtTime(e.end))}</span>
        <span>${ic('pin', 15)} ${esc(e.venue)}</span>
      </div>
      <div class="hero-chips">
        <span class="hchip">${isFree(e) ? 'Free entry' : money(feeOf(e))}</span>
        <span class="hchip">${full ? 'Event full' : (e.limit - e.registered) + ' seats left'}</span>
        <span class="hchip">${closed ? 'Registration closed' : 'Closes in ' + daysLeft(e.deadline) + ' days'}</span>
      </div>
    </div>

    <div class="grid g3 mt">
      <div class="card"><div class="kv">
        <div><div class="k">Department</div><div class="v">${esc(e.department || '—')}</div></div>
        <div><div class="k">Focal person</div><div class="v">${esc(e.focalPerson || '—')}</div></div>
        <div><div class="k">Fee</div><div class="v">${isFree(e) ? 'Free' : money(feeOf(e))}</div></div>
        <div><div class="k">Register by</div><div class="v">${esc(fmtDate(e.deadline))}</div></div>
      </div></div>
      <div class="card">
        <div class="k tiny muted" style="text-transform:uppercase;letter-spacing:.05em">Seats</div>
        <div style="font-family:Poppins;font-size:24px;font-weight:600;color:var(--navy)">${e.registered}<span class="muted" style="font-size:15px"> / ${e.limit}</span></div>
        <div class="seatbar"><i style="width:${pct}%"></i></div>
        <div class="small muted mt-s">${full ? 'This event is full' : `${e.limit - e.registered} seats remaining`}</div>
      </div>
      <div class="card">
        <div class="k tiny muted" style="text-transform:uppercase;letter-spacing:.05em">Registration closes</div>
        <div style="font-family:Poppins;font-size:24px;font-weight:600;color:${closed ? 'var(--red)' : 'var(--navy)'}">${closed ? 'Closed' : daysLeft(e.deadline) + ' days'}</div>
        <div class="small muted mt-s">${esc(fmtDate(e.deadline))} · ${esc(fmtTime(e.deadline))}</div>
      </div>
    </div>

    <div class="grid g2 mt">
      <div class="card">
        <h3>About this event</h3>
        <p class="mt-s" style="color:#334155">${esc(e.description || 'No description provided.')}</p>
        <div class="btn-row mt">
          ${registered
            ? `<button class="btn btn-danger" id="cancel">Cancel registration</button>`
            : `<button class="btn btn-primary" id="reg" ${full || closed ? 'disabled' : ''}>${full ? 'Event full' : closed ? 'Registration closed' : isFree(e) ? 'Register for free' : 'Register · ' + money(feeOf(e))}</button>`}
          <button class="btn btn-ghost" id="volunteer">Volunteer</button>
        </div>
        ${registered ? `<div class="ok mt-s">${ic('check', 13)} You are registered. Your pass is under <b>My Events</b>.</div>` : ''}
      </div>

      <div class="card">
        <h3>Competitions</h3>
        ${comps.length ? comps.map(c => `
          <div class="between mt-s" style="border-bottom:1px solid var(--line-soft);padding-bottom:10px">
            <div>
              <div style="font-weight:600;color:var(--navy)">${esc(c.title)}</div>
              <div class="small muted">${c.minMembers}–${c.maxMembers} members · ${c.feePerPerson ? money(c.feePerPerson) + ' each' : 'free'} · ${esc(fmtDate(c.date))}</div>
            </div>
            <button class="btn btn-soft btn-sm" onclick="joinTeam(${c.id}, ${c.minMembers}, ${c.maxMembers})">Join</button>
          </div>`).join('')
          : `<p class="small muted mt-s">No competitions attached to this event.</p>`}
      </div>
    </div>`);

  const reg = $('#reg');
  if (reg) reg.onclick = async () => {
    reg.disabled = true;
    try {
      await api(`events/${id}/register`, {});
      toast('Registered! Your pass is under My Events.');
      openEvent(id);
    } catch (e) { reg.disabled = false; toast(e.message, true); }
  };
  const cancel = $('#cancel');
  if (cancel) cancel.onclick = () => modal({
    title: 'Cancel registration?',
    body: 'Your seat will be released to another student. You can register again if seats remain.',
    confirmText: 'Cancel registration', danger: true,
    onConfirm: async () => { await api(`events/${id}/register`, undefined, 'DELETE'); toast('Registration cancelled.'); openEvent(id); }
  });
  $('#volunteer').onclick = () => modal({
    title: 'Volunteer for this event',
    body: `You will be added to the volunteer list for <b>${esc(e.title)}</b>. The event team will assign you a duty.`,
    confirmText: 'Send application',
    onConfirm: async () => { await api(`events/${id}/volunteer`, { departmentId: 1 }); toast('Volunteer application sent.'); }
  });
}

async function joinTeam(compId, min, max) {
  modal({
    title: 'Register your team',
    body: `
      <div class="field"><label>Team name</label><input class="input" id="tname" placeholder="Code Crushers"></div>
      <div class="field"><label>Members' emails (comma separated)</label>
        <input class="input" id="temails" placeholder="ali@au.edu.pk, sara@au.edu.pk">
        <span class="hint">Every member needs a student account at your university. Team size ${min}–${max}.</span></div>`,
    confirmText: 'Register team',
    onConfirm: async () => {
      const name = $('#tname').value.trim();
      const emails = $('#temails').value.split(',').map(s => s.trim()).filter(Boolean);
      if (!name) throw new Error('Enter a team name.');
      await api(`competitions/${compId}/teams`, { name, memberEmails: emails });
      toast('Team registered — pay the fee to the organizer.');
    }
  });
  setTimeout(() => $('#tname') && $('#tname').focus(), 60);
}

async function studentMyEvents() {
  app.innerHTML = studentShell('myevents', `<div class="grid g3">${skeletonCards(3)}</div>`);
  const [events, me] = await Promise.all([loadEvents(), api('me')]);
  S._events = events; S._me = me;
  const byId = Object.fromEntries(events.map(e => [e.id, e]));
  const regs = (me.registrations || []).filter(r => !r.cancelled);
  const teams = me.teams || [];

  app.innerHTML = studentShell('myevents', `
    <h1>My Events</h1>
    <p class="muted">Your registrations, passes and teams.</p>

    <div class="section-head"><h2>Registrations</h2><span class="small muted">${regs.length} active</span></div>
    ${regs.length ? `<div class="grid g2">${regs.map(r => {
      const e = byId[r.eventId];
      if (!e) return '';
      return `
      <div class="ticket" style="cursor:pointer" onclick="showPass(${e.id})">
        <div class="between">
          <div>
            <div class="tiny" style="color:#AFC0FF;text-transform:uppercase;letter-spacing:.08em">Entry pass · tap to open</div>
            <h3 style="margin-top:4px">${esc(e.title)}</h3>
          </div>
          <span class="pill approved" style="background:rgba(16,185,129,.22);color:#6EE7B7">Confirmed</span>
        </div>
        <div class="meta" style="color:#C7D2FE;font-size:13.5px;display:flex;gap:16px;flex-wrap:wrap;margin-top:10px">
          <span>${ic('calendar', 14)} ${esc(fmtDate(e.start))} · ${esc(fmtTime(e.start))}</span>
          <span>${ic('pin', 14)} ${esc(e.venue)}</span>
        </div>
        <div class="code">EF-${e.id}-${me.userId}</div>
        <div class="perf"></div>
        <div class="between">
          <div class="small" style="color:#C7D2FE">Show this code at the entrance</div>
          <div class="small" style="color:#C7D2FE">${isFree(e) ? 'Free entry' : money(feeOf(e))}</div>
        </div>
      </div>`;
    }).join('')}</div>` : emptyState(ic('ticket', 30), 'No registrations yet', 'Head to Explore and grab your first seat.', `<button class="btn btn-primary mt" onclick="go('explore')">Explore events</button>`)}

    <div class="section-head"><h2>My teams</h2></div>
    ${teams.length ? `<div class="grid g2">${teams.map(t => {
      const e = byId[t.eventId];
      const state = t.isPaid ? 'paid' : t.paymentRef ? 'waiting for verification' : 'payment needed';
      return `
      <div class="card">
        <div class="between">
          <div>
            <div style="font-family:Poppins;font-weight:600;color:var(--navy)">${esc(t.name)}</div>
            <div class="small muted">${esc(e ? e.title : 'Event ' + t.eventId)}</div>
          </div>
          <span class="pill ${t.isPaid ? 'paid' : 'pending'}">${state}</span>
        </div>
        <div class="small muted mt-s">Fee ${money(t.fee)}${t.paymentRef ? ' · ref ' + esc(t.paymentRef) : ''}</div>
        ${t.isLeader && !t.isPaid ? `
          <div class="row mt-s">
            <input class="input" id="ref-${t.id}" placeholder="Payment reference / transaction ID" style="flex:1;min-width:180px">
            <button class="btn btn-soft btn-sm" onclick="payTeam(${t.id})">Send</button>
          </div>` : ''}
        <div class="tiny muted mt-s">Check-in code EF-${t.eventId}-${me.userId}</div>
      </div>`;
    }).join('')}</div>` : emptyState(ic('users', 30), 'No teams yet', 'Join a competition from any event page.')}

    <div class="section-head"><h2>Volunteer</h2></div>
    ${(me.applications || []).length
      ? `<div class="notes">${me.applications.map(a => `
          <div class="note"><span class="dot"></span>
            <div><div class="msg">${esc(byId[a.eventId] ? byId[a.eventId].title : 'Event ' + a.eventId)}</div>
            <div class="when">Application · <span class="pill ${a.status === 'Approved' ? 'approved' : a.status === 'Rejected' ? 'rejected' : 'pending'}">${a.status}</span></div></div>
          </div>`).join('')}</div>`
      : emptyState(ic('user-check', 30), 'No volunteer applications', 'Open an event and choose Volunteer.')}`);
}

window.payTeam = async id => {
  const input = $('#ref-' + id);
  const ref = input.value.trim();
  if (!ref) return toast('Enter your payment reference.', true);
  try { await api(`teams/${id}/payment`, { reference: ref }); toast('Reference sent — the organizer will verify it.'); studentMyEvents(); }
  catch (e) { toast(e.message, true); }
};

async function studentAlerts() {
  app.innerHTML = studentShell('alerts', `<div class="card">${skeletonCards(1)}</div>`);
  const me = await api('me');
  const notes = me.notifications || [];
  S._unread = 0;
  const today = notes.filter(n => sameDay(n.createdAt, Date.now()));
  const earlier = notes.filter(n => !sameDay(n.createdAt, Date.now()));

  const group = (title, list) => list.length ? `
    <div class="group-title">${title}</div>
    <div class="notes">${list.map(n => `
      <div class="note"><span class="dot"></span>
        <div><div class="msg">${esc(n.message)}</div><div class="when">${esc(fmtDate(n.createdAt))} · ${esc(fmtTime(n.createdAt))}</div></div>
      </div>`).join('')}</div>` : '';

  app.innerHTML = studentShell('alerts', `
    <h1>Alerts</h1>
    <p class="muted">Updates about your registrations, teams and account.</p>
    <div class="mt">
      ${notes.length
        ? group('Today', today) + group('Earlier', earlier)
        : emptyState(ic('bell', 30), 'All caught up', 'New notifications about your events will appear here.')}
    </div>`);
}

async function studentProfile() {
  app.innerHTML = studentShell('profile', `<div class="card">${skeletonCards(1)}</div>`);
  const me = await api('me');
  app.innerHTML = studentShell('profile', `
    <h1>Profile</h1>
    <p class="muted">Your account at ${esc(me.university || S.university || '')}.</p>

    <div class="grid g2 mt">
      <div class="card">
        <div class="row">
          <div class="avatar" style="width:64px;height:64px;font-size:22px">${esc(initials(me.name))}</div>
          <div>
            <div style="font-family:Poppins;font-weight:600;font-size:19px;color:var(--navy)">${esc(me.name)}</div>
            <div class="small muted">${esc(me.email)}</div>
            <span class="pill approved mt-s" style="margin-top:6px"><span class="d"></span> Approved student</span>
          </div>
        </div>
        <div class="kv mt">
          <div><div class="k">University</div><div class="v">${esc(me.university || '—')}</div></div>
          <div><div class="k">Registration no.</div><div class="v">${esc(me.regNo || '—')}</div></div>
          <div><div class="k">Department</div><div class="v">${esc(me.department || '—')}</div></div>
          <div><div class="k">Degree program</div><div class="v">${esc(me.program || '—')}</div></div>
          <div><div class="k">Member since</div><div class="v">${esc(me.createdAt ? fmtDate(me.createdAt) : '—')}</div></div>
          <div><div class="k">Status</div><div class="v" style="color:var(--green)">${esc(me.status || 'Approved')}</div></div>
        </div>
      </div>

      <div class="card">
        <h3>Activity</h3>
        <div class="grid g2 mt-s" style="gap:12px">
          <div class="stat"><div class="accent"></div><div class="n">${(me.registrations || []).filter(r => !r.cancelled).length}</div><div class="l">Registrations</div></div>
          <div class="stat"><div class="accent" style="background:var(--green)"></div><div class="n">${(me.teams || []).length}</div><div class="l">Teams</div></div>
          <div class="stat"><div class="accent" style="background:#F59E0B"></div><div class="n">${(me.applications || []).length}</div><div class="l">Volunteer apps</div></div>
          <div class="stat"><div class="accent" style="background:#8B5CF6"></div><div class="n">${(me.attendance || []).length}</div><div class="l">Events attended</div></div>
        </div>
        <button class="btn btn-ghost btn-block mt" onclick="logout()">${ic('logout', 16)} Log out</button>
      </div>
    </div>
    <div class="mt">${pwCard()}</div>`);
}

/* =============================================================== ADMIN */
const adminTabs = role => role === 'super'
  ? [
      { id: 'overview', label: 'Dashboard', icon: 'chart' },
      { id: 'requests', label: 'Access Requests', icon: 'shield' },
      { id: 'unirequests', label: 'Uni Requests', icon: 'mail' },
      { id: 'universities', label: 'Universities', icon: 'users' },
      { id: 'users', label: 'Users', icon: 'user' },
      { id: 'events', label: 'All Events', icon: 'calendar' },
      { id: 'profile', label: 'Profile', icon: 'user' }
    ]
  : [
      { id: 'overview', label: 'Dashboard', icon: 'chart' },
      { id: 'requests', label: 'Access Requests', icon: 'shield' },
      { id: 'events', label: 'Events', icon: 'calendar' },
      { id: 'create', label: 'Create Event', icon: 'plus' },
      { id: 'competitions', label: 'Competitions', icon: 'trophy' },
      { id: 'participants', label: 'Participants', icon: 'users' },
      { id: 'students', label: 'Students', icon: 'user' },
      { id: 'profile', label: 'Profile', icon: 'user' }
    ];

let _pendingCount = 0;

function adminShell(role, active, body) {
  const tabs = adminTabs(role);
  const label = (tabs.find(t => t.id === active) || {}).label || 'Overview';
  const item = t => `<button class="side-item ${t.id === active ? 'on' : ''}" onclick="go('${t.id}')">${ic(t.icon, 17)}<span>${t.label}</span>${t.id === 'requests' && _pendingCount ? `<span class="badge">${_pendingCount}</span>` : ''}</button>`;
  return `
  <div class="shell shell-admin">
    <div class="scrim" onclick="toggleNav()"></div>
    <aside class="sidebar">
      <div class="brand side-brand" onclick="go('overview')">
        <div class="brand-mark">E</div>
        <div>EventFlow<div class="brand-sub">${role === 'super' ? 'Platform console' : esc(S.university || 'Administration')}</div></div>
      </div>
      <div class="side-label">${role === 'super' ? 'Platform' : 'Manage'}</div>
      <nav class="side-nav">${tabs.map(item).join('')}</nav>
      <div class="side-foot">
        <span class="pill neutral" style="align-self:flex-start">${S.role === 'SuperAdmin' ? 'Super admin' : S.role === 'Focal' ? 'Focal person' : 'University admin'}</span>
        <div class="side-user" onclick="go('profile')">
          <div class="avatar">${esc(initials(S.name))}</div>
          <div class="tiny"><b>${esc(S.name)}</b><div class="muted">${esc(S.email || '')}</div></div>
        </div>
        <button class="btn btn-ghost btn-sm" onclick="logout()" style="justify-content:flex-start">${ic('logout', 15)} Log out</button>
      </div>
    </aside>
    <div class="admin-col">
      <div class="topbar admintop"><div class="topbar-in">
        <button class="navtog" onclick="toggleNav()" aria-label="Open navigation">${ic('menu', 18)}</button>
        <div class="crumb">EventFlow <span>/</span> <b>${esc(label)}</b></div>
        <div class="spacer"></div>
        <div class="who"><span class="pill neutral">${S.role === 'SuperAdmin' ? 'Super admin' : S.role === 'Focal' ? 'Focal person' : 'University admin'}</span>
          <div class="avatar" onclick="go('profile')" style="cursor:pointer">${esc(initials(S.name))}</div></div>
      </div></div>
      <main>${body}</main>
      <div class="footer">EventFlow administration · ${esc(S.university || 'Platform')}</div>
    </div>
  </div>`;
}

async function renderAdmin(kind) {
  const known = ['overview', 'requests', 'unirequests', 'universities', 'users', 'events', 'create', 'competitions', 'participants', 'students', 'profile'];
  const tab = known.includes(S.route) ? S.route : (S.route === 'home' || !S.route ? 'overview' : null);
  if (tab === null) return notFound();
  try { _pendingCount = (await api('admin/requests')).length; } catch { _pendingCount = 0; }

  if (tab === 'overview') return adminOverview(kind);
  if (tab === 'requests') return adminRequests(kind);
  if (tab === 'unirequests') return adminUniRequests();
  if (tab === 'users') return adminUsers();
  if (tab === 'competitions') return adminCompetitions(kind);
  if (tab === 'participants') return adminParticipants(kind);
  if (tab === 'events') return adminEvents(kind);
  if (tab === 'create') return adminCreate(kind);
  if (tab === 'students') return adminStudents(kind);
  if (tab === 'universities') return adminUniversities();
  return adminProfile(kind);
}

async function adminOverview(kind) {
  const [events, students, requests] = await Promise.all([
    api('admin/events'), api('admin/students').catch(() => []), api('admin/requests')
  ]);
  const uniReqs = kind === 'super' ? await api('super/requests').catch(() => []) : [];
  const published = events.filter(e => e.status === 'Published').length;
  const reg = events.reduce((n, e) => n + (e.registered || 0), 0);
  const approved = students.filter(s => s.status === 'Approved').length;
  const upcoming = events.filter(e => e.status === 'Published' && new Date(e.start) > Date.now()).slice(0, 4);

  // Real-data visuals: registrations by category + latest accounts.
  const byCat = {};
  events.forEach(e => { const c = e.category || 'Other'; byCat[c] = (byCat[c] || 0) + (e.registered || 0); });
  const catEntries = Object.entries(byCat).sort((a, b) => b[1] - a[1]).slice(0, 6);
  const maxCat = Math.max(1, ...catEntries.map(x => x[1]));
  const chartHTML = catEntries.some(x => x[1] > 0)
    ? `<div class="chart">${catEntries.map(([c, v], i) => `
        <div class="cb" title="${esc(c)} — ${v} registrations">
          <span class="cv">${v}</span>
          <div class="cbar"><i style="height:${Math.max(6, Math.round((v / maxCat) * 100))}%;--d:${i * 70}ms"></i></div>
          <span class="cl">${esc(c.length > 9 ? c.slice(0, 8) + '…' : c)}</span>
        </div>`).join('')}</div>`
    : `<p class="small muted mt">No registrations yet — sign-ups will appear here as students join.</p>`;
  const recentStudents = [...students]
    .sort((a, b) => new Date(b.createdAt || 0) - new Date(a.createdAt || 0)).slice(0, 4);
  const activityHTML = recentStudents.length
    ? `<div class="act-list mt-s">${recentStudents.map(st => `
        <div class="act-row">
          <div class="avatar">${esc(initials(st.name))}</div>
          <div><div class="tiny" style="font-weight:600;color:var(--navy)">${esc(st.name)}</div>
            <div class="tiny muted">${esc(st.email)}</div></div>
          <span class="pill ${String(st.status || 'neutral').toLowerCase()}">${esc(st.status || '—')}</span>
        </div>`).join('')}</div>`
    : `<p class="small muted mt-s">No accounts yet.</p>`;

  app.innerHTML = adminShell(kind, 'overview', `
    <div class="banner">
      <div>
        <h1>${kind === 'super' ? 'Platform overview' : 'Dashboard'}</h1>
        <p>${kind === 'super' ? 'Universities, access and events across EventFlow.' : `Everything happening at ${esc(S.university || 'your university')}.`}</p>
      </div>
      <div class="b-row">
        <div class="b-date">${ic('calendar', 14)} ${fmtDay(Date.now())}</div>
        ${kind === 'super' ? '' : `<button class="btn btn-white" onclick="go('create')">${ic('plus', 16)} Create event</button>`}
      </div>
    </div>

    <div class="grid g4 mt">
      <div class="stat"><div class="accent"></div><div class="s-ic">${ic('calendar', 17)}</div><div class="n">${events.length}</div><div class="l">Total events</div></div>
      <div class="stat"><div class="accent" style="background:var(--green)"></div><div class="s-ic" style="background:var(--green-bg);color:var(--green)">${ic('check-circle', 17)}</div><div class="n">${published}</div><div class="l">Published</div></div>
      <div class="stat"><div class="accent" style="background:#F59E0B"></div><div class="s-ic" style="background:#FEF3C7;color:#B45309">${ic('ticket', 17)}</div><div class="n">${reg}</div><div class="l">Registrations</div></div>
      <div class="stat"><div class="accent" style="background:#8B5CF6"></div><div class="s-ic" style="background:#EDE9FE;color:#7C3AED">${ic('users', 17)}</div><div class="n">${kind === 'super' ? students.length : approved}</div><div class="l">${kind === 'super' ? 'Students' : 'Approved students'}</div></div>
    </div>

    <div class="grid g2 mt">
      <div class="card">
        <div class="between">
          <div><h3>Registrations by category</h3><div class="small muted mt-s">Where students are signing up</div></div>
          <span class="ic-chip">${ic('chart', 17)}</span>
        </div>
        ${chartHTML}
      </div>
      <div class="card">
        <div class="between">
          <div><h3>Recent activity</h3><div class="small muted mt-s">Latest accounts ${kind === 'super' ? 'across EventFlow' : 'on ' + esc(S.university || 'your university')}</div></div>
          <span class="ic-chip" style="background:#EDE9FE;color:#7C3AED">${ic('user-check', 17)}</span>
        </div>
        ${activityHTML}
      </div>
    </div>

    ${(requests.length || uniReqs.length) ? `
    <div class="section-head"><h2>Needs your attention</h2>
      <div class="row" style="gap:12px">
        ${uniReqs.length ? `<button class="link" onclick="go('unirequests')">Uni requests (${uniReqs.length}) →</button>` : ''}
        ${requests.length ? `<button class="link" onclick="go('requests')">All requests →</button>` : ''}
      </div></div>
    <div class="grid">${requests.slice(0, 2).map(r => requestCard(r, kind)).join('')}
      ${uniReqs.slice(0, 2).map(u => `
      <div class="req">
        <div class="uni-logo" style="width:46px;height:46px;font-size:16px">${esc(initials(u.name))}</div>
        <div class="info">
          <div class="nm">${esc(u.name)}</div>
          <div class="small muted">${esc(u.adminEmail)}</div>
          <div class="meta"><span class="chip">${u.emailDomain ? '@' + esc(u.emailDomain) : 'No domain'}</span><span class="chip">University request</span></div>
        </div>
        <div class="acts">
          <button class="btn btn-success btn-sm" onclick="uniDecision(${u.id},true,'${esc(u.name)}')">Approve</button>
          <button class="btn btn-danger btn-sm" onclick="uniDecision(${u.id},false,'${esc(u.name)}')">Reject</button>
        </div>
      </div>`).join('')}</div>` : ''}

    <div class="section-head"><h2>Upcoming events</h2>
      <button class="link" onclick="go('events')">All events →</button></div>
    ${upcoming.length ? `
    <div class="card tight" style="padding:6px 8px">
      <table class="table">
        <thead><tr><th>Event</th><th>Date</th><th>Venue</th><th>Status</th><th>Registered</th></tr></thead>
        <tbody>${upcoming.map(e => `
          <tr>
            <td class="nm">${esc(e.title)}<div class="tiny muted">${esc(e.department || '')}</div></td>
            <td>${esc(fmtDate(e.start))}</td>
            <td>${esc(e.venue)}</td>
            <td><span class="pill ${e.status.toLowerCase()}">${esc(e.status)}</span></td>
            <td>${e.registered || 0}/${e.limit}</td>
          </tr>`).join('')}</tbody>
      </table>
    </div>` : emptyState(ic('calendar', 30), 'No upcoming events', 'Create your first event to get started.')}`);
}

function requestCard(r, kind) {
  const initialsTag = initials(r.name);
  return `
  <div class="req" id="req-${r.id}">
    <div class="avatar">${esc(initialsTag)}</div>
    <div class="info">
      <div class="nm">${esc(r.name)}</div>
      <div class="small muted">${esc(r.email)}</div>
      <div class="meta">
        <span class="chip">ID · ${esc(r.regNo || '—')}</span>
        <span class="chip">${esc(r.department || 'No department')}</span>
        <span class="chip">${esc(r.program || 'No program')}</span>
      </div>
      <div class="tiny muted mt-s">Submitted ${esc(fmtDate(r.createdAt))} · <span class="pill ${r.status.toLowerCase()}">${esc(r.status)}</span></div>
    </div>
    <div class="acts">
      <button class="btn btn-success btn-sm" onclick="decide(${r.id},'approve','${esc(r.name)}')">${ic('check', 15)} Approve</button>
      <button class="btn btn-danger btn-sm" onclick="decide(${r.id},'reject','${esc(r.name)}')">${ic('x', 15)} Reject</button>
    </div>
  </div>`;
}

window.decide = (id, action, name) => modal({
  title: action === 'approve' ? `Approve ${name}?` : `Reject ${name}?`,
  body: action === 'approve'
    ? 'They will immediately get access to their university\'s events and can log in.'
    : `<div class="field" style="margin-top:10px"><label>Reason for rejection</label>
        <input class="input" id="reason" placeholder="Registration number not found…"></div>
       <span class="tiny muted">The student sees this reason on their login screen.</span>`,
  confirmText: action === 'approve' ? 'Approve' : 'Reject',
  danger: action === 'reject',
  onConfirm: async () => {
    const reason = $('#reason') ? $('#reason').value.trim() : '';
    if (action === 'reject' && !reason) throw new Error('Give a reason for rejection.');
    await api(`admin/requests/${id}/${action}`, { reason });
    toast(action === 'approve' ? `${name} approved.` : `${name} rejected.`);
    render();
  }
});

async function adminRequests(kind) {
  app.innerHTML = adminShell(kind, 'requests', `<div class="grid">${skeletonCards(3)}</div>`);
  const all = await api('admin/requests');
  const counts = {
    All: all.length,
    Pending: all.filter(r => r.status === 'Pending').length,
    Rejected: all.filter(r => r.status === 'Rejected').length
  };
  const list = S.filter === 'All' ? all : all.filter(r => r.status === S.filter);

  app.innerHTML = adminShell(kind, 'requests', `
    <div class="between">
      <div><h1>Access Requests</h1>
        <p class="muted">Students waiting for approval at ${esc(S.university || 'your university')}.</p></div>
      <span class="pill pending"><span class="d"></span> ${counts.Pending} pending</span>
    </div>

    <div class="filters mt">
      ${['All', 'Pending', 'Rejected'].map(f => `
        <button class="${S.filter === f ? 'on' : ''}" onclick="setFilter('${f}')">${f}
          <span class="count">· ${counts[f]}</span></button>`).join('')}
    </div>

    ${list.length
      ? `<div class="grid">${list.map(r => requestCard(r, kind)).join('')}</div>`
      : emptyState(ic('check-circle', 30), S.filter === 'Pending' ? 'No pending requests' : 'Nothing here',
          S.filter === 'Pending' ? 'Every student request has been handled. Nice work.' : 'Requests will show up here as students sign up.')}`);
}

window.showPass = id => {
  const e = (S._events || []).find(x => x.id === id);
  if (!e) return;
  const uid = ((S._me || {}).userId || S.userId || 0).toString().padStart(4, '0');
  const code = `EF-${e.id}-${uid}`;
  modal({
    title: 'Your entry pass',
    body: `
      <div class="pass">
        <div class="pass-top">
          <span class="pass-brand"><b>E</b> EventFlow</span>
          <span class="pass-valid">${ic('check', 12)} Valid</span>
        </div>
        <div class="pass-cat">${esc(e.category || 'Event')}</div>
        <div class="pass-title">${esc(e.title)}</div>
        <div class="pass-rows">
          <div><span>Date</span><b>${esc(fmtDate(e.start || e.date))}</b></div>
          <div><span>Time</span><b>${esc(fmtTime(e.start || e.date))}</b></div>
          <div><span>Venue</span><b>${esc(e.venue || 'TBA')}</b></div>
          <div><span>Holder</span><b>${esc(((S._me || {}).name) || S.name || '')}</b></div>
        </div>
        <div class="pass-qr">${qrSvg(e.id * 31 + uid * 7, code)}</div>
        <div class="pass-code">${esc(code)}</div>
        <div class="pass-stub"><span>Admit one</span><span>${isFree(e) ? 'Free entry' : money(feeOf(e))}</span></div>
      </div>
      <p class="tiny muted mt" style="text-align:center">Show this pass at the gate — staff scan the code or read it aloud.</p>`,
    confirmText: 'Done',
    onConfirm: async () => {}
  });
};
function qrSvg(seed, code) {
  // Deterministic pseudo-QR matrix — stable per user+event, looks the part on the pass.
  const n = 21, cell = 8;
  let h = 2166136261;
  const str = code + seed;
  for (let i = 0; i < str.length; i++) { h ^= str.charCodeAt(i); h = Math.imul(h, 16777619); }
  const rand = () => { h ^= h << 13; h ^= h >>> 17; h ^= h << 5; return (h >>> 0) / 4294967296; };
  let rects = '';
  const isFinder = (r, c) => (r < 7 && c < 7) || (r < 7 && c >= n - 7) || (r >= n - 7 && c < 7);
  for (let r = 0; r < n; r++) for (let c = 0; c < n; c++) {
    if (isFinder(r, c)) continue;
    if (rand() > 0.52) rects += `<rect x="${c * cell}" y="${r * cell}" width="${cell}" height="${cell}"/>`;
  }
  const finder = (x, y) => `
    <rect x="${x}" y="${y}" width="${cell * 7}" height="${cell * 7}" fill="none" stroke="#172554" stroke-width="${cell}"/>
    <rect x="${x + cell * 2}" y="${y + cell * 2}" width="${cell * 3}" height="${cell * 3}"/>`;
  return `<svg viewBox="0 0 ${n * cell} ${n * cell}" width="168" height="168" role="img" aria-label="Entry QR">
    <rect width="100%" height="100%" fill="#fff"/>
    <g fill="#172554">${rects}${finder(0, 0)}${finder((n - 7) * cell, 0)}${finder(0, (n - 7) * cell)}</g>
  </svg>`;
}
window.setFilter = f => { S.filter = f; render(); };

async function adminEvents(kind) {
  app.innerHTML = adminShell(kind, 'events', `<div class="card">${skeletonCards(4)}</div>`);
  const events = await api('admin/events');
  S._adminEvents = events;

  app.innerHTML = adminShell(kind, 'events', `
    <div class="between">
      <div><h1>${kind === 'super' ? 'All events' : 'Events'}</h1>
        <p class="muted">Draft, review, publish and cancel.</p></div>
      ${kind === 'super' ? '' : `<button class="btn btn-primary" onclick="go('create')">${ic('plus', 16)} Create event</button>`}
    </div>

    ${events.length ? `
    <div class="card tight mt" style="padding:6px 8px;overflow-x:auto">
      <table class="table">
        <thead><tr><th>Event</th><th>Date</th><th>Status</th><th>Registered</th><th>Actions</th></tr></thead>
        <tbody>${events.map(e => `
          <tr>
            <td class="nm">${esc(e.title)}
              <div class="tiny muted">${esc(e.department || '')}${e.remarks ? ' · ' + esc(e.remarks) : ''}</div></td>
            <td>${esc(fmtDate(e.start))}<div class="tiny muted">${esc(e.venue)}</div></td>
            <td><span class="pill ${e.status.toLowerCase()}">${esc(e.status)}</span></td>
            <td>${e.registered || 0}/${e.limit}</td>
            <td>
              <div class="row" style="gap:6px">
                ${kind !== 'super' && ['Draft', 'Rejected', 'Submitted', 'Approved'].includes(e.status) &&
                  (S.role !== 'Focal' || ['Draft', 'Rejected'].includes(e.status))
                  ? `<button class="btn btn-ghost btn-sm" onclick="evEdit(${e.id})">Edit</button>` : ''}
                ${kind !== 'super' && S.role !== 'Focal' && ['Draft', 'Rejected'].includes(e.status)
                  ? `<button class="btn btn-ghost btn-sm" onclick="evDel(${e.id})" style="color:var(--red);border-color:#fecaca">Delete</button>` : ''}
                ${e.status === 'Draft' || e.status === 'Rejected' ? `<button class="btn btn-soft btn-sm" onclick="evAct(${e.id},'submit')">Submit</button>` : ''}
                ${e.status === 'Submitted' && kind !== 'super' ? `
                  <button class="btn btn-success btn-sm" onclick="evAct(${e.id},'approve')">Approve</button>
                  <button class="btn btn-danger btn-sm" onclick="evReject(${e.id})">Reject</button>` : ''}
                ${(e.status === 'Approved' || (e.status === 'Draft' && !e.createdBy)) && kind !== 'super' ? `<button class="btn btn-blue btn-sm" onclick="evAct(${e.id},'publish')">Publish</button>` : ''}
                ${['Published', 'Approved'].includes(e.status) && kind !== 'super' ? `<button class="btn btn-ghost btn-sm" onclick="evAct(${e.id},'cancel')">Cancel</button>` : ''}
              </div>
            </td>
          </tr>`).join('')}</tbody>
      </table>
    </div>` : emptyState(ic('inbox', 30), 'No events yet', 'Create your first event to publish it to students.')}`);
}

window.evAct = async (id, action) => {
  try {
    if (action === 'approve') await api(`admin/events/${id}/review`, { approve: true, remarks: '' });
    else await api(`admin/events/${id}/${action}`, {});
    toast('Updated.'); render();
  } catch (e) { toast(e.message, true); }
};
window.evEdit = id => {
  const e = (S._adminEvents || []).find(x => x.id === id);
  if (!e) return;
  const p2 = n => String(n).padStart(2, '0');
  const dt = v => {
    if (!v) return '';
    const d = D(v);
    return `${d.getFullYear()}-${p2(d.getMonth() + 1)}-${p2(d.getDate())}T${p2(d.getHours())}:${p2(d.getMinutes())}`;
  };
  const cats = ['Workshops', 'Seminars', 'Competitions', 'Sports', 'Social', 'Conferences'];
  modal({
    title: 'Edit event',
    confirmText: 'Save changes',
    body: `
      <div class="fsec mini"><span class="fsec-n">1</span><div><b>Details</b></div></div>
      <div class="field"><label>Title</label>
        <input class="input" id="ev-title" value="${esc(e.title)}"></div>
      <div class="form-row">
        <div class="field"><label>Category</label>
          <select class="input" id="ev-cat">${cats.map(c => `<option ${c === (e.category || 'Seminars') ? 'selected' : ''}>${c}</option>`).join('')}</select></div>
        <div class="field"><label>Department</label>
          <input class="input" id="ev-dept" value="${esc(e.department || '')}"></div>
      </div>
      <div class="fsec mini"><span class="fsec-n">2</span><div><b>Place & schedule</b></div></div>
      <div class="form-row">
        <div class="field"><label>Venue</label>
          <input class="input" id="ev-venue" value="${esc(e.venue || '')}"></div>
        <div class="field"><label>Focal person</label>
          <input class="input" id="ev-focal" value="${esc(e.focalPerson || '')}"></div>
      </div>
      <div class="form-row">
        <div class="field"><label>Starts</label>
          <input class="input" id="ev-start" type="datetime-local" value="${dt(e.start)}"></div>
        <div class="field"><label>Ends</label>
          <input class="input" id="ev-end" type="datetime-local" value="${dt(e.end)}"></div>
      </div>
      <div class="form-row">
        <div class="field"><label>Registration deadline</label>
          <input class="input" id="ev-dl" type="datetime-local" value="${dt(e.deadline)}"></div>
        <div class="field"><label>Fee (Rs.)</label>
          <input class="input" id="ev-fee" type="number" min="0" value="${Number(e.fee) || 0}"></div>
      </div>
      <div class="fsec mini"><span class="fsec-n">3</span><div><b>Capacity & fees</b></div></div>
      <div class="form-row">
        <div class="field"><label>Seat limit</label>
          <input class="input" id="ev-limit" type="number" min="1" value="${Number(e.limit) || 100}"></div>
        <div class="field"><label>Volunteers needed</label>
          <input class="input" id="ev-vol" type="number" min="0" value="${Number(e.volunteersNeeded) || 0}"></div>
      </div>
      <div class="field"><label>Description</label>
        <textarea class="input" id="ev-desc">${esc(e.description || '')}</textarea></div>`,
    onConfirm: async () => {
      const v = k => $('#' + k).value;
      if (!v('ev-title').trim()) throw new Error('Give the event a title.');
      if (!v('ev-start') || !v('ev-end')) throw new Error('Set the start and end time.');
      await api(`admin/events/${id}`, {
        title: v('ev-title').trim(), category: v('ev-cat'), department: v('ev-dept').trim(),
        venue: v('ev-venue').trim(), focalPerson: v('ev-focal').trim(), description: v('ev-desc').trim(),
        start: v('ev-start'), end: v('ev-end'), deadline: v('ev-dl'),
        limit: Number(v('ev-limit')) || 100, volunteersNeeded: Number(v('ev-vol')) || 0,
        fee: Number(v('ev-fee')) || 0
      }, 'PUT');
      toast('Event updated.');
      render();
    }
  });
};

window.evDel = id => {
  const e = (S._adminEvents || []).find(x => x.id === id);
  modal({
    title: `Delete “${e ? e.title : 'event'}”?`,
    body: 'Drafts and rejected events can be removed permanently — their competitions and resources go too. This cannot be undone.',
    confirmText: 'Delete', danger: true,
    onConfirm: async () => {
      await api(`admin/events/${id}`, undefined, 'DELETE');
      toast('Event deleted.');
      render();
    }
  });
};

window.evReject = id => modal({
  title: 'Reject event',
  body: `<div class="field" style="margin-top:8px"><label>Reason</label>
    <input class="input" id="reason" placeholder="Budget details missing…"></div>`,
  confirmText: 'Reject', danger: true,
  onConfirm: async () => {
    const reason = $('#reason').value.trim();
    if (!reason) throw new Error('Give a reason for rejection.');
    await api(`admin/events/${id}/review`, { approve: false, remarks: reason });
    toast('Event rejected.');
    render();
  }
});

async function adminCreate(kind) {
  app.innerHTML = adminShell(kind, 'create', `
    <h1>Create event</h1>
    <p class="muted">It goes live as soon as you publish it.</p>
    <div class="card mt" style="max-width:760px">
      <div id="err"></div>
      <div class="fsec"><span class="fsec-n">1</span><div><b>Basic information</b><span class="tiny muted">What students will see first</span></div></div>
      <div class="field"><label>Title</label><input class="input" id="title" placeholder="TechFest 2027"></div>
      <div class="field"><label>Description</label><textarea class="input" id="description" placeholder="What is this event about?"></textarea></div>
      <div class="fsec"><span class="fsec-n">2</span><div><b>Event classification</b><span class="tiny muted">Category and owning department</span></div></div>
      <div class="form-row">
        <div class="field"><label>Category</label>
          <select class="input" id="category">${CATS.filter(c => c.name !== 'All').map(c => `<option>${c.name}</option>`).join('')}</select></div>
        <div class="field"><label>Department</label><input class="input" id="department" placeholder="Computing"></div>
      </div>
      <div class="fsec"><span class="fsec-n">3</span><div><b>Department & focal person</b><span class="tiny muted">Who runs this event on campus</span></div></div>
      <div class="field"><label>Focal person</label><input class="input" id="focalPerson" placeholder="Dr. Sana Ahmed"></div>
      <div class="fsec"><span class="fsec-n">4</span><div><b>Venue & scheduling</b><span class="tiny muted">Where it happens and when</span></div></div>
      <div class="form-row">
        <div class="field"><label>Venue</label><input class="input" id="venue" placeholder="Main Auditorium"></div>
        <div class="field"><label>Registration deadline</label><input class="input" id="deadline" type="datetime-local"></div>
      </div>
      <div class="form-row">
        <div class="field"><label>Starts</label><input class="input" id="start" type="datetime-local"></div>
        <div class="field"><label>Ends</label><input class="input" id="end" type="datetime-local"></div>
      </div>
      <div class="fsec"><span class="fsec-n">5</span><div><b>Registration settings</b><span class="tiny muted">Seats and entry fee</span></div></div>
      <div class="form-row">
        <div class="field"><label>Participant limit</label><input class="input" id="limit" type="number" value="100" min="1"></div>
        <div class="field"><label>Fee (Rs., 0 = free)</label><input class="input" id="fee" type="number" value="0" min="0"></div>
      </div>
      <div class="fsec"><span class="fsec-n">6</span><div><b>Volunteers & extra details</b><span class="tiny muted">Hands needed on the day</span></div></div>
      <div class="field"><label>Volunteers needed</label><input class="input" id="volunteersNeeded" type="number" value="0" min="0"></div>
      <div class="btn-row mt">
        <button class="btn btn-primary" id="save">Save event</button>
        <button class="btn btn-ghost" onclick="go('events')">Cancel</button>
      </div>
    </div>`);

  const pad = n => String(n).padStart(2, '0');
  const local = d => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
  const inDays = n => { const d = new Date(Date.now() + n * 86400000); d.setHours(9, 0, 0, 0); return local(d); };
  $('#start').value = inDays(7);
  $('#end').value = inDays(7);
  $('#deadline').value = inDays(6);

  $('#save').onclick = async () => {
    const v = id => $('#' + id).value;
    const payload = {
      title: v('title').trim(), category: v('category'), department: v('department').trim(),
      venue: v('venue').trim(), focalPerson: v('focalPerson').trim(), description: v('description').trim(),
      start: v('start'), end: v('end'), deadline: v('deadline'),
      limit: Number(v('limit')) || 100, volunteersNeeded: Number(v('volunteersNeeded')) || 0, fee: Number(v('fee')) || 0
    };
    if (!payload.title) return ($('#err').innerHTML = '<div class="err">Give the event a title.</div>');
    if (!payload.start || !payload.end) return ($('#err').innerHTML = '<div class="err">Set the start and end time.</div>');
    const btn = $('#save'); btn.disabled = true; btn.textContent = 'Saving…';
    try {
      await api('admin/events', payload);
      toast('Event created.');
      go('events');
    } catch (e) {
      btn.disabled = false; btn.textContent = 'Save event';
      $('#err').innerHTML = `<div class="err">${esc(e.message)}</div>`;
    }
  };
}

async function adminStudents(kind) {
  app.innerHTML = adminShell(kind, 'students', `<div class="card">${skeletonCards(4)}</div>`);
  const students = await api('admin/students');

  app.innerHTML = adminShell(kind, 'students', `
    <div class="between">
      <div>
        <h1>Students</h1>
        <p class="muted">${students.length} student account${students.length === 1 ? '' : 's'} at ${esc(S.university || 'your university')}.</p>
      </div>
      <button class="btn btn-primary" onclick="enrollStudent()">${ic('plus', 16)} Enroll student</button>
    </div>
    ${students.length ? `
    <div class="card tight mt" style="padding:6px 8px;overflow-x:auto">
      <table class="table">
        <thead><tr><th>Student</th><th>Registration no.</th><th>Department</th><th>Program</th><th>Status</th><th>Joined</th></tr></thead>
        <tbody>${students.map(s => `
          <tr>
            <td><div class="row" style="gap:10px">
              <div class="avatar" style="width:34px;height:34px;font-size:12px">${esc(initials(s.name))}</div>
              <div><div class="nm">${esc(s.name)}</div><div class="tiny muted">${esc(s.email)}</div></div>
            </div></td>
            <td>${esc(s.regNo || '—')}</td>
            <td>${esc(s.department || '—')}</td>
            <td>${esc(s.program || '—')}</td>
            <td><span class="pill ${s.status.toLowerCase()}">${esc(s.status)}</span></td>
            <td class="small muted">${esc(fmtDate(s.createdAt))}</td>
          </tr>`).join('')}</tbody>
      </table>
    </div>` : emptyState(ic('cap', 30), 'No students yet', 'Students appear here as soon as they sign up and get approved.')}`);
}

async function adminUniversities() {
  app.innerHTML = adminShell('super', 'universities', `<div class="card">${skeletonCards(3)}</div>`);
  const orgs = await api('super/organizations');

  app.innerHTML = adminShell('super', 'universities', `
    <div class="between">
      <div><h1>Universities</h1><p class="muted">Domains that can sign students up.</p></div>
      <button class="btn btn-primary" onclick="addUniversity()">${ic('plus', 16)} Add university</button>
    </div>
    <div class="grid g2 mt">
      ${orgs.map(o => `
        <div class="card">
          <div class="between">
            <div class="row">
              <div class="uni-logo" style="width:44px;height:44px;font-size:16px;box-shadow:none">${esc(initials(o.name))}</div>
              <div>
                <div style="font-family:Poppins;font-weight:600;color:var(--navy)">${esc(o.name)}</div>
                <div class="small muted">${o.students} student${o.students === 1 ? '' : 's'}</div>
              </div>
            </div>
            <span class="pill ${o.isApproved ? 'approved' : 'pending'}">${o.isApproved ? 'Active' : 'Suspended'}</span>
          </div>
          <div class="kv mt-s" style="grid-template-columns:1fr 1fr">
            <div><div class="k">Email domain</div><div class="v">${o.emailDomain ? '@' + esc(o.emailDomain) : '—'}</div></div>
            <div><div class="k">Invite code</div><div class="v">${esc(o.inviteCode || '—')}</div></div>
          </div>
          <div class="mt-s">
            <div class="k tiny muted" style="text-transform:uppercase;letter-spacing:.05em">Allotted admins</div>
            <div class="row" style="gap:6px;margin-top:4px;flex-wrap:wrap">
              ${(o.admins || []).length ? o.admins.map(a => `<span class="chip">${esc(a)}</span>`).join('') : '<span class="small muted">None yet — use “Allot admin”.</span>'}
            </div>
          </div>
          <div class="btn-row mt-s">
            <button class="btn btn-soft btn-sm" onclick="allotAdmin(${o.id})">Allot admin</button>
            <button class="btn btn-ghost btn-sm" onclick="orgAct(${o.id},'invite-code')">New invite code</button>
            <button class="btn ${o.isApproved ? 'btn-danger' : 'btn-success'} btn-sm" onclick="orgAct(${o.id},'${o.isApproved ? 'suspend' : 'approve'}')">
              ${o.isApproved ? 'Suspend' : 'Approve'}</button>
          </div>
        </div>`).join('')}
    </div>`);
}

window.orgAct = async (id, action) => {
  try { await api(`super/organizations/${id}/${action}`, {}); toast('Updated.'); render(); }
  catch (e) { toast(e.message, true); }
};
/* ---- University requests (super) ---- */
window.uniDecision = (id, approve, name) => modal({
  title: approve ? `Approve ${name}?` : `Reject ${name}?`,
  body: approve
    ? 'Their admin can log in right away and start enrolling students. The university becomes selectable in student signup.'
    : 'The university request and its admin account are removed. They can register again later.',
  confirmText: approve ? 'Approve university' : 'Reject',
  danger: !approve,
  onConfirm: async () => {
    await api(`super/organizations/${id}/${approve ? 'approve' : 'reject'}`, {});
    toast(approve ? `${name} approved.` : `${name} rejected.`);
    render();
  }
});

async function adminUniRequests() {
  app.innerHTML = adminShell('super', 'unirequests', `<div class="card">${skeletonCards(3)}</div>`);
  const list = await api('super/requests');
  app.innerHTML = adminShell('super', 'unirequests', `
    <h1>University Requests</h1>
    <p class="muted">Universities that asked to join EventFlow. Approving activates them and lets their admin in.</p>
    ${list.length ? `<div class="grid mt">${list.map(u => `
      <div class="req">
        <div class="uni-logo" style="width:46px;height:46px;font-size:16px">${esc(initials(u.name))}</div>
        <div class="info">
          <div class="nm">${esc(u.name)}</div>
          <div class="small muted">${esc(u.adminEmail)} · Admin: ${esc(u.adminName)}</div>
          <div class="meta">
            <span class="chip">${u.emailDomain ? '@' + esc(u.emailDomain) : 'No domain'}</span>
            <span class="chip">Pending</span>
          </div>
        </div>
        <div class="acts">
          <button class="btn btn-success btn-sm" onclick="uniDecision(${u.id},true,'${esc(u.name)}')">Approve</button>
          <button class="btn btn-danger btn-sm" onclick="uniDecision(${u.id},false,'${esc(u.name)}')">Reject</button>
        </div>
      </div>`).join('')}</div>`
      : emptyState(ic('school', 30), 'No pending requests', 'When a university registers from the login screen (“Register your university”), it shows up here for approval.')}`);
}

/* ---- Users (super) ---- */
window.setUserRole = r => { S.userRole = r; render(); };
window.resetPw = id => confirmModal({
  title: 'Reset password?',
  body: 'They get a brand-new one-time password and the old one stops working immediately.',
  confirmText: 'Reset',
  danger: true,
  onConfirm: async () => {
    const r = await api(`super/users/${id}/reset-password`, { method: 'POST' });
    if (!r) return;
    setTimeout(() => credsModal('Password reset — copy it now, shown once', r.email, r.password), 0);
  }
});
async function adminUsers() {
  app.innerHTML = adminShell('super', 'users', `<div class="card">${skeletonCards(4)}</div>`);
  const users = await api('super/users');
  const q = (S.userQuery || '').toLowerCase();
  const role = S.userRole || 'All';
  const list = users.filter(u =>
    (role === 'All' || u.role === role) &&
    (!q || (u.name + ' ' + u.email + ' ' + (u.university || '')).toLowerCase().includes(q)));
  const roles = ['All', 'Student', 'Admin', 'Focal', 'SuperAdmin'];
  app.innerHTML = adminShell('super', 'users', `
    <h1>Users</h1>
    <p class="muted">${users.length} accounts across EventFlow — students, admins and super admins.</p>
    <div class="searchbar">${ic('search', 18)}
      <input class="input" id="uq" placeholder="Search name, email or university…" value="${esc(S.userQuery || '')}"></div>
    <div class="filters">
      ${roles.map(r => `<button class="${role === r ? 'on' : ''}" onclick="setUserRole('${r}')">${r === 'All' ? 'All roles' : r}<span class="count"> · ${r === 'All' ? users.length : users.filter(u => u.role === r).length}</span></button>`).join('')}
    </div>
    ${list.length ? `
    <div class="card tight" style="padding:6px 8px;overflow-x:auto">
      <table class="table">
        <thead><tr><th>User</th><th>Role</th><th>University</th><th>Status</th><th>Joined</th><th></th></tr></thead>
        <tbody>${list.map(u => `
          <tr>
            <td><div class="row" style="gap:10px">
              <div class="avatar" style="width:34px;height:34px;font-size:12px">${esc(initials(u.name))}</div>
              <div><div class="nm">${esc(u.name)}</div><div class="tiny muted">${esc(u.email)}</div></div>
            </div></td>
            <td><span class="chip">${esc(u.role)}</span></td>
            <td>${esc(u.university || '—')}</td>
            <td><span class="pill ${esc(u.status).toLowerCase()}">${esc(u.status)}</span></td>
            <td class="small muted">${esc(fmtDate(u.createdAt))}</td>
            <td><button class="btn btn-soft btn-sm" onclick="resetPw(${u.id})">Reset password</button></td>
          </tr>`).join('')}</tbody>
      </table>
    </div>` : emptyState(ic('search', 30), 'No users match', 'Try another search term or role filter.')}`);
  const i = $('#uq');
  i.addEventListener('input', e => {
    S.userQuery = e.target.value;
    clearTimeout(i._t);
    i._t = setTimeout(() => {
      render();
      const j = $('#uq');
      if (j) { j.focus(); j.setSelectionRange(j.value.length, j.value.length); }
    }, 260);
  });
}

/* ---- Competitions (admin) ---- */
async function adminCompetitions() {
  app.innerHTML = adminShell('admin', 'competitions', `<div class="card">${skeletonCards(3)}</div>`);
  const [events, comps] = await Promise.all([api('admin/events'), api('admin/competitions')]);
  const sel = S.compEvent || (events[0] && events[0].id) || 0;
  app.innerHTML = adminShell('admin', 'competitions', `
    <h1>Competitions</h1>
    <p class="muted">Team contests attached to your events — students register teams from the event page.</p>
    <div class="grid g2 mt">
      <div class="card">
        <h3>Add competition</h3>
        <div id="cerr" class="mt-s"></div>
        ${events.length ? `
        <div class="field"><label>Event</label>
          <select class="input" id="c-event">${events.map(e => `<option value="${e.id}" ${e.id == sel ? 'selected' : ''}>${esc(e.title)}</option>`).join('')}</select></div>
        <div class="field"><label>Title</label><input class="input" id="c-title" placeholder="Robo Wars"></div>
        <div class="form-row">
          <div class="field"><label>Min members</label><input class="input" id="c-min" type="number" value="2" min="1"></div>
          <div class="field"><label>Max members</label><input class="input" id="c-max" type="number" value="4" min="1"></div>
        </div>
        <div class="form-row">
          <div class="field"><label>Fee per person (Rs.)</label><input class="input" id="c-fee" type="number" value="0" min="0"></div>
          <div class="field"><label>Date</label><input class="input" id="c-date" type="datetime-local"></div>
        </div>
        <div class="field"><label>Duration (minutes)</label><input class="input" id="c-dur" type="number" value="60" min="15"></div>
        <button class="btn btn-primary btn-block" id="c-save">Create competition</button>`
          : `<div class="mt-s">${emptyState(ic('trophy', 30), 'Create an event first', 'Competitions live inside events.', `<button class="btn btn-primary mt" onclick="go('create')">Create event</button>`)}</div>`}
      </div>
      <div class="card">
        <h3>All competitions</h3>
        ${comps.length ? `<div class="notes mt-s">${comps.map(c => `
          <div class="note">
            <span class="dot" style="background:#F59E0B"></span>
            <div style="flex:1">
              <div class="msg"><b>${esc(c.title)}</b> · ${esc(c.eventTitle)}</div>
              <div class="when">${c.minMembers}–${c.maxMembers} members · ${c.feePerPerson ? money(c.feePerPerson) : 'free'} · ${esc(fmtDate(c.date))} · ${c.durationMinutes} min</div>
            </div>
            <button class="btn btn-danger btn-sm" onclick="delComp(${c.id})">Delete</button>
          </div>`).join('')}</div>`
          : emptyState(ic('trophy', 30), 'No competitions yet', 'Create one on the left — it appears on the event page with team registration.')}
      </div>
    </div>`);
  const pad = n => String(n).padStart(2, '0');
  const d = new Date(Date.now() + 7 * 86400000); d.setHours(9, 0, 0, 0);
  $('#c-date').value = `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
  $('#c-save').onclick = async () => {
    const v = id => $('#' + id).value;
    if (!v('c-title').trim()) { $('#cerr').innerHTML = '<div class="err">Give the competition a title.</div>'; return; }
    const btn = $('#c-save'); btn.disabled = true;
    try {
      await api(`admin/events/${v('c-event')}/competitions`, {
        title: v('c-title').trim(),
        minMembers: +v('c-min') || 1,
        maxMembers: +v('c-max') || 1,
        feePerPerson: +v('c-fee') || 0,
        date: v('c-date'),
        durationMinutes: +v('c-dur') || 60
      });
      toast('Competition created.');
      render();
    } catch (e) {
      $('#cerr').innerHTML = `<div class="err">${esc(e.message)}</div>`;
      btn.disabled = false;
    }
  };
}
window.delComp = id => modal({
  title: 'Delete competition?',
  body: 'Teams registered for it are removed too. This cannot be undone.',
  confirmText: 'Delete', danger: true,
  onConfirm: async () => {
    await api(`admin/competitions/${id}`, undefined, 'DELETE');
    toast('Competition deleted.');
    render();
  }
});

/* ---- Participants (admin) ---- */
window.markPresent = async (eventId, userId) => {
  try { await api(`admin/events/${eventId}/attendance/${userId}`, {}); toast('Checked in.'); render(); }
  catch (e) { toast(e.message, true); }
};
window.volDecide = async (eventId, appId, approve) => {
  try {
    await api(`admin/events/${eventId}/applications/${appId}/${approve ? 'approve' : 'reject'}`, {});
    toast(approve ? 'Volunteer approved.' : 'Volunteer rejected.');
    render();
  } catch (e) { toast(e.message, true); }
};
async function adminParticipants() {
  app.innerHTML = adminShell('admin', 'participants', `<div class="card">${skeletonCards(4)}</div>`);
  const events = await api('admin/events');
  if (!events.length) {
    return void (app.innerHTML = adminShell('admin', 'participants',
      emptyState(ic('users', 30), 'No events yet', 'Create an event first — participants appear as students register.',
        `<button class="btn btn-primary mt" onclick="go('create')">Create event</button>`)));
  }
  const sel = events.some(x => x.id == S.partEvent) ? S.partEvent : events[0].id;
  S.partEvent = sel;
  const [details, depts] = await Promise.all([
    api(`admin/events/${sel}/details`),
    api('departments').catch(() => [])
  ]);
  const deptName = id => (depts.find(d => d.id === id) || {}).name || '—';
  const ev = events.find(x => x.id == sel);
  app.innerHTML = adminShell('admin', 'participants', `
    <div class="between">
      <div><h1>Participants</h1><p class="muted">People, check-ins and volunteer reviews for one event.</p></div>
      <select class="input" id="p-event" style="max-width:320px">${events.map(x => `<option value="${x.id}" ${x.id == sel ? 'selected' : ''}>${esc(x.title)}</option>`).join('')}</select>
    </div>
    <div class="grid g4 mt">
      <div class="stat"><div class="accent"></div><div class="n">${details.people.length}</div><div class="l">People</div></div>
      <div class="stat"><div class="accent" style="background:var(--green)"></div><div class="n">${details.present.length}</div><div class="l">Checked in</div></div>
      <div class="stat"><div class="accent" style="background:#F59E0B"></div><div class="n">${details.applications.length}</div><div class="l">Volunteer apps</div></div>
      <div class="stat"><div class="accent" style="background:#8B5CF6"></div><div class="n">${details.competitions.length}</div><div class="l">Competitions</div></div>
    </div>

    <div class="section-head"><h2>People — ${esc(ev ? ev.title : '')}</h2></div>
    ${details.people.length ? `
    <div class="card tight" style="padding:6px 8px;overflow-x:auto">
      <table class="table">
        <thead><tr><th>Name</th><th>Email</th><th>Attendance</th></tr></thead>
        <tbody>${details.people.map(p => {
          const here = details.present.includes(p.id);
          return `<tr>
            <td class="nm">${esc(p.name)}</td>
            <td class="small">${esc(p.email)}</td>
            <td>${here ? '<span class="pill approved">Present</span>'
              : `<button class="btn btn-soft btn-sm" onclick="markPresent(${sel},${p.id})">Mark present</button>`}</td>
          </tr>`;
        }).join('')}</tbody>
      </table>
    </div>` : emptyState(ic('cap', 30), 'Nobody yet', 'Students, teams and volunteers appear here as they register.')}

    <div class="section-head"><h2>Volunteer applications</h2></div>
    ${details.applications.length ? `<div class="notes">${details.applications.map(a => {
      const person = details.people.find(pp => pp.id === a.userId) || { name: 'User ' + a.userId };
      const duties = details.assignments.filter(x => x.userId === a.userId);
      return `<div class="note">
        <span class="dot" style="background:${a.status === 'Approved' ? 'var(--green)' : a.status === 'Rejected' ? 'var(--red)' : '#F59E0B'}"></span>
        <div style="flex:1">
          <div class="msg"><b>${esc(person.name)}</b> · ${esc(deptName(a.departmentId))}</div>
          <div class="when">${duties.length ? duties.map(dd => esc(dd.responsibility)).join(', ') : 'No duty assigned yet'}</div>
        </div>
        <div class="row" style="gap:6px">
          <span class="pill ${esc(a.status).toLowerCase()}">${esc(a.status)}</span>
          ${a.status === 'Pending' ? `
            <button class="btn btn-success btn-sm" onclick="volDecide(${sel},${a.id},true)">Approve</button>
            <button class="btn btn-danger btn-sm" onclick="volDecide(${sel},${a.id},false)">Reject</button>` : ''}
        </div>
      </div>`;
    }).join('')}</div>` : emptyState(ic('user-check', 30), 'No applications', 'Volunteer applications from students appear here for review.')}`);
  $('#p-event').onchange = e => { S.partEvent = +e.target.value; render(); };
}

window.addUniversity = () => modal({
  title: 'Add university',
  body: `
    <div class="field"><label>University name</label><input class="input" id="uname" placeholder="Comsats University Islamabad"></div>
    <div class="field"><label>Student email domain</label><input class="input" id="udomain" placeholder="ciit.edu.pk">
      <span class="hint">Students must sign up with an address ending in this domain. Admin credentials are allotted on the next screen.</span></div>`,
  confirmText: 'Create & allot admin',
  onConfirm: async () => {
    const name = $('#uname').value.trim(), domain = $('#udomain').value.trim().toLowerCase();
    if (!name) throw new Error('Enter a university name.');
    const r = await api('super/organizations', { name, emailDomain: domain });
    render();
    setTimeout(() => credsModal('University created — admin credentials allotted', r.admin.email, r.admin.password), 0);
  }
});

// Shows allotted credentials once, with copy buttons.
function credsModal(title, email, password) {
  modal({
    title,
    body: `
      <div class="err" style="background:var(--amber-bg);color:var(--amber)">Save these now — they are shown only once.</div>
      <div class="card tight" style="background:var(--lavender);border-color:#c7d2fe">
        <div class="tiny muted" style="text-transform:uppercase;letter-spacing:.06em">Email</div>
        <div class="between"><b style="word-break:break-all">${esc(email)}</b>
          <button class="btn btn-soft btn-sm" data-copy="${esc(email)}">Copy</button></div>
        <div class="tiny muted mt-s" style="text-transform:uppercase;letter-spacing:.06em">Password</div>
        <div class="between"><b style="font-family:monospace;letter-spacing:.05em">${esc(password)}</b>
          <button class="btn btn-soft btn-sm" data-copy="${esc(password)}">Copy</button></div>
      </div>
      <p class="small muted mt-s">The university admin logs in with these, then approves access requests and enrolls students.</p>`,
    confirmText: 'Done',
    onConfirm: async () => {}
  });
  document.querySelectorAll('#modal-root [data-copy]').forEach(b => {
    b.onclick = () => {
      const text = b.dataset.copy;
      const done = () => toast('Copied to clipboard');
      const fallback = () => {
        const ta = document.createElement('textarea');
        ta.value = text; document.body.appendChild(ta); ta.select();
        try { document.execCommand('copy'); done(); } catch { toast('Copy manually: ' + text); }
        ta.remove();
      };
      if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(text).then(done).catch(fallback);
      else fallback();
    };
  });
}

window.allotAdmin = async id => {
  try {
    const r = await api(`super/organizations/${id}/admins`, {});
    credsModal('Admin credentials allotted', r.email, r.password);
  } catch (e) { toast(e.message, true); }
};

window.enrollStudent = () => modal({
  title: 'Enroll student',
  body: `
    <div class="field"><label>Full name</label><input class="input" id="e-name" placeholder="Ali Raza"></div>
    <div class="field"><label>University email</label><input class="input" id="e-email" type="email" placeholder="ali@au.edu.pk"></div>
    <div class="field"><label>Registration number</label><input class="input" id="e-reg" placeholder="2023-FAIET-0142"></div>
    <div class="form-row">
      <div class="field"><label>Department</label>
        <select class="input" id="e-dept"><option value="">Select</option>${DEPARTMENTS.map(x => `<option>${x}</option>`).join('')}</select></div>
      <div class="field"><label>Degree program</label>
        <select class="input" id="e-prog"><option value="">Select</option>${PROGRAMS.map(x => `<option>${x}</option>`).join('')}</select></div>
    </div>
    <div class="field"><label>Password (optional)</label>
      <input class="input" id="e-pass" type="password" placeholder="Leave blank to generate one">
      <span class="hint">The student is enrolled as <b>Approved</b> — no approval wait. Credentials are shown after enrolling.</span></div>`,
  confirmText: 'Enroll student',
  onConfirm: async () => {
    const g = id => document.getElementById(id);
    const r = await api('admin/students', {
      name: g('e-name').value.trim(), email: g('e-email').value.trim(), regNo: g('e-reg').value.trim(),
      department: g('e-dept').value, program: g('e-prog').value, password: g('e-pass').value || undefined
    });
    render();
    setTimeout(() => credsModal('Student enrolled', r.email, r.password), 0);
  }
});

async function adminProfile(kind) {
  const tabs = adminTabs(kind);
  app.innerHTML = adminShell(kind, 'profile', `
    <h1>Profile</h1>
    <div class="grid g2 mt">
      <div class="card">
        <div class="row">
          <div class="avatar" style="width:64px;height:64px;font-size:22px">${esc(initials(S.name))}</div>
          <div>
            <div style="font-family:Poppins;font-weight:600;font-size:19px;color:var(--navy)">${esc(S.name)}</div>
            <div class="small muted">${esc(S.email)}</div>
            <span class="pill neutral" style="margin-top:6px">${kind === 'super' ? 'Super admin' : 'University admin'}</span>
          </div>
        </div>
        <div class="kv mt">
          <div><div class="k">University</div><div class="v">${esc(S.university || 'EventFlow platform')}</div></div>
          <div><div class="k">Role</div><div class="v">${esc(S.role)}</div></div>
        </div>
        <button class="btn btn-ghost btn-block mt" onclick="logout()">${ic('logout', 16)} Log out</button>
      </div>
      <div class="card">
        <h3>Quick actions</h3>
        <div class="grid mt-s" style="gap:10px">
          ${tabs.filter(t => t.id !== 'profile').map(t => `
            <button class="btn btn-soft" style="justify-content:flex-start" onclick="go('${t.id}')">${ic(t.icon, 16)} ${t.label}</button>`).join('')}
        </div>
      </div>
    </div>
    <div class="mt">${pwCard()}</div>`);
}

/* ------------------------------------------------------- change password */
function pwCard() {
  return `
  <div class="card" style="max-width:560px">
    <div class="row" style="gap:10px">${ic('shield', 18)}<h3>Change password</h3></div>
    <div id="pwerr" class="mt-s"></div>
    <div class="field"><label>Current password</label>
      <div class="pw-wrap">
        <input class="input" id="pw-cur" type="password" autocomplete="current-password">
        <button type="button" class="pw-eye" id="pw-cur-eye" onclick="pwToggle('pw-cur')" aria-label="Show password">${ic('eye', 17)}</button>
      </div></div>
    <div class="form-row">
      <div class="field"><label>New password</label>
        <div class="pw-wrap">
          <input class="input" id="pw-new" type="password" placeholder="Minimum 8 characters" autocomplete="new-password">
          <button type="button" class="pw-eye" id="pw-new-eye" onclick="pwToggle('pw-new')" aria-label="Show password">${ic('eye', 17)}</button>
        </div></div>
      <div class="field"><label>Confirm new password</label>
        <div class="pw-wrap">
          <input class="input" id="pw-cfm" type="password" autocomplete="new-password">
          <button type="button" class="pw-eye" id="pw-cfm-eye" onclick="pwToggle('pw-cfm')" aria-label="Show password">${ic('eye', 17)}</button>
        </div></div>
    </div>
    <button class="btn btn-primary btn-block" id="pw-go" onclick="changePw()">Update password</button>
  </div>`;
}
window.changePw = async () => {
  const v = id => $('#' + id).value;
  const err = $('#pwerr');
  if (!v('pw-cur')) { err.innerHTML = '<div class="err">Enter your current password.</div>'; return; }
  if (v('pw-new').length < 8) { err.innerHTML = '<div class="err">New password needs 8 or more characters.</div>'; return; }
  if (v('pw-new') !== v('pw-cfm')) { err.innerHTML = '<div class="err">New passwords do not match.</div>'; return; }
  err.innerHTML = '';
  const btn = $('#pw-go');
  if (btn) { btn.disabled = true; btn.classList.add('busy'); }
  try {
    await api('auth/change-password', { currentPassword: v('pw-cur'), newPassword: v('pw-new') });
    toast('Password updated. Use it next time you log in.');
    ['pw-cur', 'pw-new', 'pw-cfm'].forEach(id => { $('#' + id).value = ''; });
  } catch (e) {
    err.innerHTML = `<div class="err">${esc(e.message)}</div>`;
  } finally {
    if (btn) { btn.disabled = false; btn.classList.remove('busy'); }
  }
};

/* ----------------------------------------------------------------- misc */
window.logout = () => {
  clearSession();
  S.route = 'home';
  location.hash = '';
  render();
  toast('Logged out.');
};
window.go = go;
window.openEvent = openEvent;
window.setCategory = setCategory;
window.clearFilters = clearFilters;
window.joinTeam = joinTeam;
window.render = render;

/* ------------------------------------------------- navbar scroll polish */
document.body.insertAdjacentHTML('afterbegin', '<div class="scroll-prog" id="sprog"></div>');
addEventListener('scroll', () => {
  const y = scrollY > 6;
  document.querySelectorAll('.topbar').forEach(t => t.classList.toggle('scrolled', y));
  const h = document.documentElement;
  const bar = document.getElementById('sprog');
  if (bar) bar.style.width = (h.scrollHeight - h.clientHeight > 0
    ? (h.scrollTop / (h.scrollHeight - h.clientHeight)) * 100 : 0) + '%';
}, { passive: true });

render();
