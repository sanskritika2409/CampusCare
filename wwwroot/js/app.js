// CampusCare front end: plain JavaScript + Bootstrap 5.
// It only talks to the ASP.NET Core API through fetch() and a JWT token.

const API = '/api';
const STEPS = ['Raised', 'Assigned', 'InProgress', 'Resolved', 'Closed'];
const PRIORITIES = ['Low', 'Medium', 'High', 'Urgent'];

const TABS = {
  Student: [['complaints', 'My complaints']],
  Staff: [['complaints', 'Assigned to me']],
  Admin: [['dashboard', 'Dashboard'], ['complaints', 'All complaints']]
};

const state = {
  token: localStorage.getItem('cc_token'),
  user: JSON.parse(localStorage.getItem('cc_user') || 'null'),
  categories: [],
  staff: [],
  tab: null,
  page: 1,
  filters: { search: '', status: '', priority: '', categoryId: '' }
};

let charts = [];
let searchTimer = null;

// ---------- small helpers ----------

const $ = (selector) => document.querySelector(selector);

// every piece of user text goes through esc() before it touches innerHTML
const esc = (value) => String(value ?? '').replace(/[&<>"']/g, (ch) => (
  { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch]
));

const statusLabel = (s) => (s === 'InProgress' ? 'In Progress' : s);
const ticketNo = (id) => 'CC-' + String(id).padStart(4, '0');

function fmtDate(value) {
  if (!value) return '-';
  return new Date(value).toLocaleString('en-IN', {
    day: '2-digit', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit'
  });
}

function fmtHours(h) {
  if (h === null || h === undefined) return '-';
  return h >= 48 ? (h / 24).toFixed(1) + ' days' : h + ' hrs';
}

function statusBadge(s) {
  return `<span class="badge-soft st-${esc(s)}">${esc(statusLabel(s))}</span>`;
}

function priorityBadge(p) {
  return `<span class="badge-soft pr-${esc(p)}">${esc(p)}</span>`;
}

// the five-segment bar that shows where a complaint is in the workflow
function rail(status, extraClass = '') {
  const at = STEPS.indexOf(status);
  const cells = STEPS.map((_, i) => {
    const cls = i < at ? 'done' : i === at ? 'now' : '';
    return `<span class="${cls}"></span>`;
  }).join('');
  return `<div class="rail ${extraClass}">${cells}</div>`;
}

function toast(message, type = 'success') {
  const el = document.createElement('div');
  el.className = `toast align-items-center text-bg-${type} border-0`;
  el.setAttribute('role', 'alert');
  el.innerHTML = `<div class="d-flex"><div class="toast-body">${esc(message)}</div>
    <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button></div>`;
  $('#toasts').appendChild(el);
  new bootstrap.Toast(el, { delay: 3500 }).show();
  el.addEventListener('hidden.bs.toast', () => el.remove());
}

function errorHtml(err) {
  const details = Object.values(err.details || {}).flat();
  const list = details.length ? `<ul class="mb-0 mt-1 ps-3">${details.map((d) => `<li>${esc(d)}</li>`).join('')}</ul>` : '';
  return `<div class="alert alert-danger py-2 mb-3">${esc(err.message)}${list}</div>`;
}

const modal = (id) => bootstrap.Modal.getOrCreateInstance(document.getElementById(id));

// ---------- talking to the API ----------

async function api(path, { method = 'GET', body, form } = {}) {
  const headers = {};
  if (state.token) headers['Authorization'] = 'Bearer ' + state.token;

  let payload;
  if (form) {
    payload = form;
  } else if (body) {
    headers['Content-Type'] = 'application/json';
    payload = JSON.stringify(body);
  }

  const res = await fetch(API + path, { method, headers, body: payload });

  let data = null;
  try { data = await res.json(); } catch { /* empty body */ }

  if (!res.ok) {
    if (res.status === 401 && state.token) {
      logout();
      throw new Error('Your session has expired. Please log in again.');
    }
    const fallback = res.status === 403 ? 'You are not allowed to do that.' : 'Request failed (' + res.status + ').';
    const err = new Error((data && data.message) || fallback);
    err.details = data && data.errors;
    throw err;
  }
  return data;
}

// ---------- login / register ----------

function renderAuth(mode = 'login') {
  const demo = [
    ['Student', 'aman@campus.edu', 'Student@123'],
    ['Staff', 'ravi@campus.edu', 'Staff@123'],
    ['Admin', 'admin@campus.edu', 'Admin@123']
  ];


  const staffRegisterForm = `
    <h4 class="mb-1">Staff registration</h4><p class="text-muted mb-4">Staff accounts are activated after Admin approval.</p><div id="authError"></div>
    <form id="staffRegisterForm"><div class="mb-3"><label class="form-label">Full name</label><input name="fullName" class="form-control" required minlength="2"></div>
    <div class="mb-3"><label class="form-label">Email</label><input name="email" type="email" class="form-control" required></div>
    <div class="row g-2 mb-3"><div class="col"><label class="form-label">Department</label><input name="department" class="form-control" required></div><div class="col"><label class="form-label">Designation</label><input name="designation" class="form-control" required></div></div>
    <div class="mb-3"><label class="form-label">Employee ID (optional)</label><input name="employeeId" class="form-control"></div><div class="mb-3"><label class="form-label">Password</label><input name="password" type="password" class="form-control" minlength="6" required></div>
    <button class="btn btn-primary w-100">Submit registration</button></form><p class="mt-3 small"><a href="#" id="goLogin">Back to login</a></p>`;

  const loginForm = `
    <h4 class="mb-1">Log in</h4>
    <p class="text-muted mb-4">Use your college email.</p>
    <div id="authError"></div>
    <form id="loginForm">
      <div class="mb-3"><label class="form-label">Email</label>
        <input name="email" type="email" class="form-control" required autocomplete="username"></div>
      <div class="mb-3"><label class="form-label">Password</label>
        <input name="password" type="password" class="form-control" required autocomplete="current-password"></div>
      <button class="btn btn-primary w-100">Log in</button>
    </form>
    <p class="mt-3 mb-4 small">New student? <a href="#" id="goRegister">Create an account</a></p>
    <div class="border-top pt-3">
      <div class="small text-muted mb-2">Demo accounts, click to log in</div>
      ${demo.map(([r, e, p]) => `<button class="btn btn-outline-secondary btn-sm demo-chip me-1 mb-1" data-email="${e}" data-pass="${p}">${r}</button>`).join('')}
    </div>`;

  const registerForm = `
    <h4 class="mb-1">Create your account</h4>
    <p class="text-muted mb-4">Register as a student. Staff registrations require Admin approval.</p>
    <div id="authError"></div>
    <form id="registerForm">
      <div class="mb-3"><label class="form-label">Full name</label>
        <input name="fullName" class="form-control" required minlength="2" maxlength="100"></div>
      <div class="mb-3"><label class="form-label">Email</label>
        <input name="email" type="email" class="form-control" required></div>
      <div class="row g-3 mb-3">
        <div class="col-7"><label class="form-label">Password</label>
          <input name="password" type="password" class="form-control" required minlength="6" autocomplete="new-password">
          <div class="form-text">6+ characters, a letter and a number.</div></div>
        <div class="col-5"><label class="form-label">Room no.</label>
          <input name="roomNumber" class="form-control" maxlength="50" placeholder="B-204"></div>
      </div>
      <button class="btn btn-primary w-100">Create student account</button>
      <p class="mt-3 small">Staff member? <a href="#" id="goStaffRegister">Register as Staff</a></p>
    </form>
    <p class="mt-3 small">Already registered? <a href="#" id="goLogin">Log in</a></p>`;

  $('#app').innerHTML = `
    <div class="auth-wrap">
      <section class="auth-side d-none d-lg-flex">
        <div>
          <div class="brand-mark mb-4"><i class="bi bi-tools"></i></div>
          <h1 class="display-6 mb-3">CampusCare</h1>
          <p class="mb-4">Report a hostel or campus problem, watch it move from Raised to Closed, and see how long fixes really take.</p>
          <ul class="list-unstyled side-points">
            <li><i class="bi bi-check2-circle"></i>Electricity, Wi-Fi, plumbing, cleanliness and labs</li>
            <li><i class="bi bi-check2-circle"></i>Every status change is recorded with who and when</li>
            <li><i class="bi bi-check2-circle"></i>Admin reports on resolution time and staff workload</li>
          </ul>
        </div>
      </section>
      <section class="auth-main"><div class="auth-card">${mode === 'login' ? loginForm : mode === 'staffregister' ? staffRegisterForm : registerForm}</div></section>
    </div>`;

  if (mode === 'login') {
    $('#loginForm').addEventListener('submit', (e) => {
      e.preventDefault();
      const f = new FormData(e.target);
      submitAuth('/auth/login', { email: f.get('email'), password: f.get('password') });
    });
    $('#goRegister').addEventListener('click', (e) => { e.preventDefault(); renderAuth('register'); });
    document.querySelectorAll('.demo-chip').forEach((btn) =>
      btn.addEventListener('click', () => submitAuth('/auth/login', { email: btn.dataset.email, password: btn.dataset.pass })));
  } else if (mode === 'staffregister') {
    $('#staffRegisterForm').addEventListener('submit', async (e) => { e.preventDefault(); const f=new FormData(e.target); try { const r=await api('/auth/register-staff',{method:'POST',body:{fullName:f.get('fullName'),email:f.get('email'),password:f.get('password'),department:f.get('department'),designation:f.get('designation'),employeeId:f.get('employeeId')||null}}); $('#authError').innerHTML=`<div class='alert alert-success'>${esc(r.message)} <a href='#' id='goLogin'>Log in</a></div>`; $('#goLogin').addEventListener('click',ev=>{ev.preventDefault();renderAuth('login');}); } catch(err){$('#authError').innerHTML=errorHtml(err);} });
    $('#goLogin').addEventListener('click', (e) => { e.preventDefault(); renderAuth('login'); });
  } else {
    $('#registerForm').addEventListener('submit', (e) => {
      e.preventDefault();
      const f = new FormData(e.target);
      submitAuth('/auth/register', {
        fullName: f.get('fullName'), email: f.get('email'),
        password: f.get('password'), roomNumber: f.get('roomNumber') || null
      });
    });
    $('#goLogin').addEventListener('click', (e) => { e.preventDefault(); renderAuth('login'); });
    $('#goStaffRegister')?.addEventListener('click', (e) => { e.preventDefault(); renderAuth('staffregister'); });
  }
}

async function submitAuth(path, body) {
  try {
    const res = await api(path, { method: 'POST', body });
    state.token = res.token;
    state.user = res.user;
    localStorage.setItem('cc_token', res.token);
    localStorage.setItem('cc_user', JSON.stringify(res.user));
    state.tab = null;
    await boot();
  } catch (err) {
    const box = $('#authError');
    if (box) box.innerHTML = errorHtml(err);
  }
}

function logout() {
  localStorage.removeItem('cc_token');
  localStorage.removeItem('cc_user');
  state.token = null;
  state.user = null;
  charts.forEach((c) => c.destroy());
  charts = [];
  renderAuth('login');
}

// ---------- main layout ----------

async function boot() {
  if (!state.token || !state.user) return renderAuth('login');
  try {
    state.categories = await api('/categories');
    state.staff = state.user.role === 'Admin' ? await api('/users/staff') : [];
  } catch (err) {
    return; // api() already sent the user back to the login screen if the token was bad
  }
  renderShell();
}

function renderShell() {
  const u = state.user;
  const tabs = TABS[u.role];
  if (!tabs.some((t) => t[0] === state.tab)) state.tab = tabs[0][0];

  $('#app').innerHTML = `
    <nav class="navbar navbar-dark app-nav">
      <div class="container">
        <span class="navbar-brand d-flex align-items-center gap-2 fw-semibold mb-0">
          <span class="brand-mark"><i class="bi bi-tools"></i></span>CampusCare
        </span>
        <div class="d-flex align-items-center gap-3 text-white">
          <div class="text-end lh-sm hide-sm">
            <div class="small fw-semibold">${esc(u.fullName)}</div>
            <div class="small opacity-75">${esc(u.role)}</div>
          </div>
          <button class="btn btn-sm btn-outline-light" id="logoutBtn">Log out</button>
        </div>
      </div>
    </nav>
    <main class="container py-4">
      ${tabs.length > 1 ? `<ul class="nav nav-underline mb-4">
        ${tabs.map(([key, name]) => `<li class="nav-item"><a href="#" class="nav-link ${key === state.tab ? 'active' : ''}" data-tab="${key}">${name}</a></li>`).join('')}
      </ul>` : ''}
      <div id="content"></div>
    </main>`;

  $('#logoutBtn').addEventListener('click', logout);
  document.querySelectorAll('[data-tab]').forEach((a) => a.addEventListener('click', (e) => {
    e.preventDefault();
    state.tab = a.dataset.tab;
    state.page = 1;
    renderShell();
  }));

  if (state.tab === 'dashboard') renderDashboard();
  else renderComplaints();
}

// ---------- complaint list ----------

function renderComplaints() {
  const role = state.user.role;
  const f = state.filters;
  const heading = { Student: 'My complaints', Staff: 'Assigned to me', Admin: 'All complaints' }[role];
  const sub = {
    Student: 'Everything you have raised, and where it stands.',
    Staff: 'Jobs given to you. Open one to start work or mark it resolved.',
    Admin: 'Search, filter and assign complaints.'
  }[role];

  const opt = (value, text, current) => `<option value="${esc(value)}" ${String(current) === String(value) ? 'selected' : ''}>${esc(text)}</option>`;

  $('#content').innerHTML = `
    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
      <div><h4 class="mb-0">${heading}</h4><div class="text-muted small">${sub}</div></div>
      ${role === 'Student' ? '<button class="btn btn-primary" id="newBtn"><i class="bi bi-plus-lg me-1"></i>New complaint</button>' : ''}
    </div>
    <div class="card mb-3"><div class="card-body">
      <div class="row g-2">
        <div class="col-12 col-md-4"><input id="fSearch" class="form-control" placeholder="Search title or description" value="${esc(f.search)}"></div>
        <div class="col-6 col-md-2"><select id="fStatus" class="form-select">
          <option value="">Any status</option>${STEPS.map((s) => opt(s, statusLabel(s), f.status)).join('')}</select></div>
        <div class="col-6 col-md-2"><select id="fPriority" class="form-select">
          <option value="">Any priority</option>${PRIORITIES.map((p) => opt(p, p, f.priority)).join('')}</select></div>
        <div class="col-6 col-md-2"><select id="fCategory" class="form-select">
          <option value="">Any category</option>${state.categories.map((c) => opt(c.id, c.name, f.categoryId)).join('')}</select></div>
        <div class="col-6 col-md-2"><button class="btn btn-outline-secondary w-100" id="clearBtn">Clear</button></div>
      </div>
    </div></div>
    <div id="listArea"></div>`;

  const applyFilters = () => {
    state.filters = {
      search: $('#fSearch').value.trim(),
      status: $('#fStatus').value,
      priority: $('#fPriority').value,
      categoryId: $('#fCategory').value
    };
    state.page = 1;
    loadList();
  };

  $('#fSearch').addEventListener('input', () => {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(applyFilters, 350);   // wait until the user stops typing
  });
  ['#fStatus', '#fPriority', '#fCategory'].forEach((id) => $(id).addEventListener('change', applyFilters));
  $('#clearBtn').addEventListener('click', () => {
    state.filters = { search: '', status: '', priority: '', categoryId: '' };
    state.page = 1;
    renderComplaints();
  });
  if (role === 'Student') $('#newBtn').addEventListener('click', () => openForm());

  loadList();
}

async function loadList() {
  const area = $('#listArea');
  if (!area) return;

  const params = new URLSearchParams({ page: state.page, pageSize: 8 });
  Object.entries(state.filters).forEach(([k, v]) => { if (v) params.set(k, v); });

  try {
    const res = await api('/complaints?' + params.toString());
    if (res.items.length === 0) {
      const canRaise = state.user.role === 'Student';
      area.innerHTML = `<div class="card"><div class="card-body text-center py-5">
        <div class="fs-5 mb-1">No complaints found</div>
        <div class="text-muted">${canRaise ? 'Nothing matches yet. Use New complaint to report a problem.' : 'Nothing matches these filters.'}</div></div></div>`;
      return;
    }

    const showRaisedBy = state.user.role !== 'Student';
    area.innerHTML = `
      <div class="card"><div class="table-responsive">
        <table class="table table-borderless align-middle mb-0 complaint-table">
          <thead><tr>
            <th>Ticket</th><th>Complaint</th><th class="hide-sm">Priority</th><th>Status</th>
            ${showRaisedBy ? '<th class="hide-sm">Raised by</th>' : ''}
            <th class="hide-sm">Assigned to</th><th class="hide-sm">Raised on</th>
          </tr></thead>
          <tbody>
            ${res.items.map((c) => `
              <tr data-id="${c.id}">
                <td class="ticket-no">${ticketNo(c.id)}</td>
                <td><div class="fw-medium">${esc(c.title)}${c.hasPhoto ? ' <i class="bi bi-image text-muted"></i>' : ''}</div>
                    <div class="small text-muted">${esc(c.category)}</div></td>
                <td class="hide-sm">${priorityBadge(c.priority)}</td>
                <td>${statusBadge(c.status)}${rail(c.status, 'rail-mini mt-2')}</td>
                ${showRaisedBy ? `<td class="hide-sm">${esc(c.createdBy)}</td>` : ''}
                <td class="hide-sm">${c.assignedTo ? esc(c.assignedTo) : '<span class="text-muted">Not assigned</span>'}</td>
                <td class="hide-sm small">${fmtDate(c.createdAt)}</td>
              </tr>`).join('')}
          </tbody>
        </table>
      </div></div>
      <div class="d-flex justify-content-between align-items-center mt-3">
        <div class="small text-muted">${res.totalCount} complaint${res.totalCount === 1 ? '' : 's'}, page ${res.page} of ${res.totalPages}</div>
        <div class="btn-group">
          <button class="btn btn-outline-secondary btn-sm" id="prevBtn" ${res.page <= 1 ? 'disabled' : ''}>Previous</button>
          <button class="btn btn-outline-secondary btn-sm" id="nextBtn" ${res.page >= res.totalPages ? 'disabled' : ''}>Next</button>
        </div>
      </div>`;

    area.querySelectorAll('tbody tr').forEach((row) => row.addEventListener('click', () => openDetail(row.dataset.id)));
    $('#prevBtn').addEventListener('click', () => { state.page--; loadList(); });
    $('#nextBtn').addEventListener('click', () => { state.page++; loadList(); });
  } catch (err) {
    area.innerHTML = errorHtml(err);
  }
}

// ---------- complaint details ----------

async function openDetail(id) {
  let c;
  try {
    c = await api('/complaints/' + id);
  } catch (err) {
    return toast(err.message, 'danger');
  }

  const stepNames = STEPS.map((s) => {
    const at = STEPS.indexOf(c.status);
    const i = STEPS.indexOf(s);
    return `<div class="${i < at ? 'done' : i === at ? 'now' : ''}">${statusLabel(s)}</div>`;
  }).join('');

  $('#detailBody').innerHTML = `
    <div class="modal-header">
      <div>
        <div class="ticket-no">${ticketNo(c.id)} &middot; ${esc(c.category)}</div>
        <h5 class="modal-title mt-1">${esc(c.title)}</h5>
      </div>
      <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
    </div>
    <div class="modal-body">
      <div class="d-flex gap-2 mb-1">${statusBadge(c.status)}${priorityBadge(c.priority)}</div>
      ${rail(c.status, 'rail-big')}
      <div class="rail-names mb-4">${stepNames}</div>

      <div id="detailError"></div>

      <p style="white-space: pre-wrap">${esc(c.description)}</p>

      <div class="row g-3 small mb-4">
        <div class="col-6 col-md-3"><div class="text-muted">Raised by</div>${esc(c.createdBy)}</div>
        <div class="col-6 col-md-3"><div class="text-muted">Location</div>${esc(c.location || '-')}</div>
        <div class="col-6 col-md-3"><div class="text-muted">Assigned to</div>${esc(c.assignedTo || 'Not assigned yet')}</div>
        <div class="col-6 col-md-3"><div class="text-muted">Time to resolve</div>${fmtHours(c.resolutionHours)}</div>
      </div>

      ${c.photoUrl ? `<div class="mb-4"><a href="${esc(c.photoUrl)}" target="_blank" rel="noopener"><img class="photo-thumb" src="${esc(c.photoUrl)}" alt="Complaint photo"></a></div>` : ''}

      ${actionBox(c)}

      <h6 class="mb-3">History</h6>
      <ul class="timeline">
        ${c.history.map((h) => `
          <li>
            <div class="fw-medium">${h.fromStatus ? statusLabel(h.fromStatus) + ' to ' : ''}${statusLabel(h.toStatus)}</div>
            <div class="small text-muted">${esc(h.changedBy)} on ${fmtDate(h.changedAt)}</div>
            ${h.remarks ? `<div class="small mt-1">${esc(h.remarks)}</div>` : ''}
          </li>`).join('')}
      </ul>
    </div>`;

  wireActions(c);
  modal('detailModal').show();
}

// the buttons shown depend on who is looking and what status the complaint is in
function actionBox(c) {
  const u = state.user;
  const isOwner = u.role === 'Student' && c.createdById === u.id;
  const canWork = (u.role === 'Staff' && c.assignedToId === u.id) || u.role === 'Admin';
  const parts = [];

  if (u.role === 'Admin' && (c.status === 'Raised' || c.status === 'Assigned')) {
    parts.push(`
      <label class="form-label small mb-1">${c.status === 'Raised' ? 'Assign to' : 'Reassign to'}</label>
      <div class="d-flex gap-2">
        <select id="staffSelect" class="form-select">
          ${state.staff.map((s) => `<option value="${s.id}" ${s.id === c.assignedToId ? 'selected' : ''}>${esc(s.fullName)} (${s.activeComplaints} open)</option>`).join('')}
        </select>
        <button class="btn btn-primary" id="assignBtn">Assign</button>
      </div>`);
  }
  if (canWork && c.status === 'Assigned') {
    parts.push('<button class="btn btn-primary" data-next="InProgress">Start work</button>');
  }
  if (canWork && c.status === 'InProgress') {
    parts.push(`
      <label class="form-label small mb-1">What was done to fix it?</label>
      <textarea id="remarks" class="form-control mb-2" rows="2" maxlength="300" placeholder="Replaced the faulty switch and tested it"></textarea>
      <button class="btn btn-primary" data-next="Resolved">Mark as resolved</button>`);
  }
  if (c.status === 'Resolved' && (isOwner || u.role === 'Admin')) {
    parts.push(`
      <div class="small mb-2">${isOwner ? 'Is the problem fixed? Closing confirms it.' : 'Close this complaint on behalf of the student.'}</div>
      <button class="btn btn-primary" data-next="Closed">Confirm and close</button>`);
  }
  if (isOwner && c.status === 'Raised') {
    parts.push('<button class="btn btn-outline-primary" id="editBtn"><i class="bi bi-pencil me-1"></i>Edit complaint</button>');
  }

  return parts.length ? `<div class="action-box mb-4">${parts.join('<hr class="my-3">')}</div>` : '';
}

function wireActions(c) {
  const showError = (err) => { $('#detailError').innerHTML = errorHtml(err); };

  const assignBtn = $('#assignBtn');
  if (assignBtn) assignBtn.addEventListener('click', async () => {
    try {
      await api(`/complaints/${c.id}/assign`, { method: 'PUT', body: { staffId: Number($('#staffSelect').value) } });
      toast('Complaint assigned');
      await refreshAfterChange(c.id);
    } catch (err) { showError(err); }
  });

  document.querySelectorAll('#detailBody [data-next]').forEach((btn) => btn.addEventListener('click', async () => {
    const remarksBox = $('#remarks');
    try {
      await api(`/complaints/${c.id}/status`, {
        method: 'PUT',
        body: { newStatus: btn.dataset.next, remarks: remarksBox ? remarksBox.value.trim() : null }
      });
      toast('Status updated to ' + statusLabel(btn.dataset.next));
      await refreshAfterChange(c.id);
    } catch (err) { showError(err); }
  }));

  const editBtn = $('#editBtn');
  if (editBtn) editBtn.addEventListener('click', () => {
    modal('detailModal').hide();
    openForm(c);
  });
}

async function refreshAfterChange(id) {
  if (state.user.role === 'Admin') state.staff = await api('/users/staff');
  await openDetail(id);
  if (state.tab === 'dashboard') renderDashboard(); else loadList();
}

// ---------- new / edit complaint ----------

function openForm(existing = null) {
  const c = existing || {};
  const cats = state.categories.map((k) =>
    `<option value="${k.id}" ${k.id === c.categoryId ? 'selected' : ''}>${esc(k.name)}</option>`).join('');
  const prios = PRIORITIES.map((p) =>
    `<option value="${p}" ${(c.priority || 'Medium') === p ? 'selected' : ''}>${p}</option>`).join('');

  $('#formBody').innerHTML = `
    <form id="complaintForm" novalidate>
      <div class="modal-header">
        <h5 class="modal-title">${existing ? 'Edit complaint ' + ticketNo(c.id) : 'Raise a complaint'}</h5>
        <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
      </div>
      <div class="modal-body">
        <div id="formError"></div>
        <div class="mb-3"><label class="form-label">Title</label>
          <input name="title" class="form-control" maxlength="120" required value="${esc(c.title || '')}" placeholder="Short summary of the problem"></div>
        <div class="row g-3 mb-3">
          <div class="col-md-4"><label class="form-label">Category</label>
            <select name="categoryId" class="form-select" required><option value="">Choose...</option>${cats}</select></div>
          <div class="col-md-4"><label class="form-label">Priority</label>
            <select name="priority" class="form-select">${prios}</select></div>
          <div class="col-md-4"><label class="form-label">Location</label>
            <input name="location" class="form-control" maxlength="100" value="${esc(c.location || '')}" placeholder="Room, block, lab"></div>
        </div>
        <div class="mb-3"><label class="form-label">Description</label>
          <textarea name="description" class="form-control" rows="4" maxlength="1000" required placeholder="What is wrong, since when, anything staff should know">${esc(c.description || '')}</textarea></div>
        <div class="mb-1"><label class="form-label">Photo <span class="text-muted">(optional)</span></label>
          <input name="photo" type="file" class="form-control" accept="image/png,image/jpeg,image/webp">
          <div class="form-text">JPG, PNG or WEBP, up to 2 MB.</div></div>
      </div>
      <div class="modal-footer">
        <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Cancel</button>
        <button type="submit" class="btn btn-primary" id="saveBtn">${existing ? 'Save changes' : 'Submit complaint'}</button>
      </div>
    </form>`;

  $('#complaintForm').addEventListener('submit', async (e) => {
    e.preventDefault();
    const f = new FormData(e.target);
    const file = f.get('photo');
    const box = $('#formError');
    box.innerHTML = '';

    if (!f.get('categoryId')) {
      box.innerHTML = errorHtml(new Error('Please choose a category.'));
      return;
    }
    if (file && file.size > 2 * 1024 * 1024) {
      box.innerHTML = errorHtml(new Error('Photo must be 2 MB or smaller.'));
      return;
    }

    const body = {
      title: f.get('title').trim(),
      description: f.get('description').trim(),
      categoryId: Number(f.get('categoryId')),
      priority: f.get('priority'),
      location: f.get('location').trim() || null
    };

    const saveBtn = $('#saveBtn');
    saveBtn.disabled = true;
    try {
      const saved = existing
        ? await api('/complaints/' + c.id, { method: 'PUT', body })
        : await api('/complaints', { method: 'POST', body });

      if (file && file.size > 0) {
        const fd = new FormData();
        fd.append('file', file);
        try {
          await api(`/complaints/${saved.id}/photo`, { method: 'POST', form: fd });
        } catch (photoErr) {
          toast('Complaint saved, but the photo failed: ' + photoErr.message, 'warning');
        }
      }

      modal('formModal').hide();
      toast(existing ? 'Complaint updated' : 'Complaint submitted');
      state.page = 1;
      loadList();
    } catch (err) {
      box.innerHTML = errorHtml(err);
    } finally {
      saveBtn.disabled = false;
    }
  });

  modal('formModal').show();
}

// ---------- admin dashboard ----------

async function renderDashboard() {
  $('#content').innerHTML = '<div class="text-muted py-5 text-center">Loading report...</div>';

  let r;
  try {
    r = await api('/reports/summary');
  } catch (err) {
    $('#content').innerHTML = errorHtml(err);
    return;
  }

  const tile = (num, label, extra = '') =>
    `<div class="col-6 col-lg-3"><div class="card stat ${extra}"><div class="num">${num}</div><div class="lbl">${label}</div></div></div>`;

  $('#content').innerHTML = `
    <div class="mb-3 d-flex justify-content-between align-items-center"><div><h4 class="mb-0">Dashboard</h4>
      <div class="text-muted small">Live numbers from the complaints database.</div></div><button class="btn btn-outline-primary" id="exportReports">Export CSV</button></div>

    <div class="row g-3 mb-3">
      ${tile(r.total, 'Total complaints')}
      ${tile(r.open, 'Still open')}
      ${tile(r.overdue, 'Open for more than 48 hours', r.overdue > 0 ? 'warn' : '')}
      ${tile(fmtHours(r.avgResolutionHours), 'Average time to resolve')}
    </div>

    <div class="row g-3 mb-3">
      <div class="col-lg-4"><div class="card h-100"><div class="card-body">
        <h6>By status</h6><div class="chart-box"><canvas id="chStatus"></canvas></div></div></div></div>
      <div class="col-lg-8"><div class="card h-100"><div class="card-body">
        <h6>Raised in the last 14 days</h6><div class="chart-box"><canvas id="chTrend"></canvas></div></div></div></div>
    </div>

    <div class="row g-3 mb-3">
      <div class="col-lg-6"><div class="card h-100"><div class="card-body">
        <h6>Complaints by category</h6><div class="chart-box"><canvas id="chCategory"></canvas></div></div></div></div>
      <div class="col-lg-6"><div class="card h-100"><div class="card-body">
        <h6>Average hours to resolve, by category</h6><div class="chart-box"><canvas id="chResolve"></canvas></div></div></div></div>
    </div>

    <div class="card"><div class="card-body">
      <h6 class="mb-3">Staff workload</h6>
      <div class="table-responsive"><table class="table table-sm align-middle mb-0">
        <thead><tr><th>Staff member</th><th class="text-end">Assigned in total</th><th class="text-end">Open right now</th></tr></thead>
        <tbody>${r.staffWorkload.map((s) =>
          `<tr><td>${esc(s.name)}</td><td class="text-end">${s.totalAssigned}</td><td class="text-end">${s.active}</td></tr>`).join('')}
        </tbody></table></div>
    </div></div>`;

  drawCharts(r);
  $('#exportReports').addEventListener('click', async()=>{try{const resp=await fetch(API+'/reports/export.csv',{headers:{Authorization:'Bearer '+state.token}});if(!resp.ok)throw new Error('Export failed');const blob=await resp.blob();const a=document.createElement('a');a.href=URL.createObjectURL(blob);a.download='CampusCare-complaints.csv';a.click();URL.revokeObjectURL(a.href);}catch(e){alert(e.message);}});
  loadPendingStaff();
}

async function loadPendingStaff(){
 try { const list=await api('/admin/pending-staff'); if(!list.length)return; const box=document.createElement('div');box.className='card mt-3';box.innerHTML=`<div class="card-body"><h6>Pending staff approvals (${list.length})</h6><div class="table-responsive"><table class="table table-sm"><thead><tr><th>Name</th><th>Email</th><th>Department</th><th>Designation</th><th></th></tr></thead><tbody>${list.map(u=>`<tr><td>${esc(u.fullName)}</td><td>${esc(u.email)}</td><td>${esc(u.department||'')}</td><td>${esc(u.designation||'')}</td><td><button class="btn btn-sm btn-success me-1" data-approve="${u.id}">Approve</button><button class="btn btn-sm btn-outline-danger" data-reject="${u.id}">Reject</button></td></tr>`).join('')}</tbody></table></div></div>`;$('#content').append(box);box.querySelectorAll('[data-approve]').forEach(b=>b.onclick=async()=>{await api(`/admin/staff/${b.dataset.approve}/approve`,{method:'PUT'});renderDashboard();});box.querySelectorAll('[data-reject]').forEach(b=>b.onclick=async()=>{if(confirm('Reject this staff registration?')){await api(`/admin/staff/${b.dataset.reject}/reject`,{method:'PUT'});renderDashboard();}}); }catch(e){console.warn(e);}
}

function drawCharts(r) {
  charts.forEach((c) => c.destroy());
  charts = [];

  const steel = '#243b53';
  const hivis = '#e8590c';
  const statusColors = { Raised: '#a9b4c0', Assigned: '#5b9bd5', InProgress: '#f0a030', Resolved: '#4caf72', Closed: steel };
  const common = { maintainAspectRatio: false, plugins: { legend: { display: false } } };

  charts.push(new Chart($('#chStatus'), {
    type: 'doughnut',
    data: {
      labels: r.byStatus.map((x) => statusLabel(x.label)),
      datasets: [{ data: r.byStatus.map((x) => x.count), backgroundColor: r.byStatus.map((x) => statusColors[x.label]), borderWidth: 0 }]
    },
    options: { ...common, cutout: '60%', plugins: { legend: { display: true, position: 'bottom' } } }
  }));

  charts.push(new Chart($('#chTrend'), {
    type: 'line',
    data: {
      labels: r.trend.map((x) => x.label),
      datasets: [{ data: r.trend.map((x) => x.count), borderColor: hivis, backgroundColor: 'rgba(232,89,12,.12)', fill: true, tension: .3, pointRadius: 3 }]
    },
    options: { ...common, scales: { y: { beginAtZero: true, ticks: { precision: 0 } } } }
  }));

  charts.push(new Chart($('#chCategory'), {
    type: 'bar',
    data: { labels: r.byCategory.map((x) => x.label), datasets: [{ data: r.byCategory.map((x) => x.count), backgroundColor: steel, borderRadius: 3 }] },
    options: { ...common, scales: { y: { beginAtZero: true, ticks: { precision: 0 } } } }
  }));

  charts.push(new Chart($('#chResolve'), {
    type: 'bar',
    data: { labels: r.resolutionByCategory.map((x) => x.label), datasets: [{ data: r.resolutionByCategory.map((x) => x.hours), backgroundColor: hivis, borderRadius: 3 }] },
    options: { ...common, indexAxis: 'y', scales: { x: { beginAtZero: true } } }
  }));
}

// ---------- start ----------
boot();
