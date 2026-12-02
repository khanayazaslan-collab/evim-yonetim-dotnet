const api = '/api';
const $ = (selector) => document.querySelector(selector);
const money = (value) => new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' }).format(value || 0);
const dateText = (value) => value ? new Date(`${value}T00:00:00`).toLocaleDateString('tr-TR') : 'Tarih yok';
let authMode = 'login';

function showNotice(message, type = 'success') {
  const box = $('#notice'); box.className = `alert alert-${type}`; box.textContent = message;
  window.setTimeout(() => box.classList.add('d-none'), 3500);
}
function showAuthNotice(message, type = 'danger') {
  const box = $('#authNotice'); box.className = `alert alert-${type}`; box.textContent = message;
}
async function request(path, options = {}) {
  const response = await fetch(`${api}${path}`, {
    credentials: 'same-origin',
    ...options,
    headers: { 'Content-Type': 'application/json', ...(options.headers || {}) }
  });
  if (!response.ok) {
    let message = response.status === 401 ? 'E-posta veya şifre hatalı ya da oturum süren dolmuş.' : 'İşlem gerçekleştirilemedi.';
    try { const body = await response.json(); message = body.message || message; } catch {}
    throw new Error(message);
  }
  return response.status === 204 ? null : response.json();
}
function escapeHtml(value) { return String(value ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c])); }
function showApp(user) {
  $('#authScreen').classList.add('d-none'); $('#appShell').classList.remove('d-none');
  $('#currentUser').textContent = `${user.name || 'Kullanıcı'} · ${user.role || 'Member'}`;
  setView('dashboard');
}
function showLogin() { $('#appShell').classList.add('d-none'); $('#authScreen').classList.remove('d-none'); }
function setAuthMode(mode) {
  authMode = mode;
  const register = mode === 'register';
  $('#loginForm').classList.toggle('d-none', register);
  $('#registerForm').classList.toggle('d-none', !register);
  $('#authTitle').textContent = register ? 'Aramıza katıl.' : 'Tekrar hoş geldin.';
  $('#authSubtitle').textContent = register ? 'Evim hesabını oluştur.' : 'Evini yönetmek için hesabına giriş yap.';
  $('#authSwitchText').textContent = register ? 'Zaten hesabın var mı?' : 'Hesabın yok mu?';
  $('#authSwitch').textContent = register ? 'Giriş yap' : 'Kayıt ol';
  $('#authNotice').classList.add('d-none');
}
$('#authSwitch').addEventListener('click', () => setAuthMode(authMode === 'login' ? 'register' : 'login'));
$('#loginForm').addEventListener('submit', async (event) => {
  event.preventDefault(); const form = event.currentTarget; const data = Object.fromEntries(new FormData(form));
  try { const user = await request('/auth/login', { method: 'POST', body: JSON.stringify(data) }); form.reset(); showApp(user); }
  catch (e) { showAuthNotice(e.message); }
});
$('#registerForm').addEventListener('submit', async (event) => {
  event.preventDefault(); const form = event.currentTarget; const data = Object.fromEntries(new FormData(form));
  try { const result = await request('/auth/register', { method: 'POST', body: JSON.stringify(data) }); form.reset(); setAuthMode('login'); showAuthNotice(result.message, 'success'); }
  catch (e) { showAuthNotice(e.message); }
});
$('#logoutBtn').addEventListener('click', async () => { try { await request('/auth/logout', { method: 'POST' }); showLogin(); } catch (e) { showNotice(e.message, 'danger'); } });

function setView(name) {
  document.querySelectorAll('.view').forEach(v => v.classList.add('d-none'));
  $(`#${name}View`).classList.remove('d-none');
  document.querySelectorAll('.nav-link').forEach(b => b.classList.toggle('active', b.dataset.view === name));
  const titles = { dashboard: 'Genel Bakış', tasks: 'Görevler', expenses: 'Giderler', inventory: 'Stok Yönetimi', calendar: 'Takvim', meals: 'Yemek Planı' };
  $('#pageTitle').textContent = titles[name];
  const loaders = { dashboard: loadDashboard, tasks: loadTasks, expenses: loadExpenses, inventory: loadInventory, calendar: loadCalendar, meals: loadMeals };
  loaders[name]?.();
}
document.querySelectorAll('[data-view]').forEach(b => b.addEventListener('click', () => setView(b.dataset.view)));
document.querySelectorAll('[data-go]').forEach(b => b.addEventListener('click', () => setView(b.dataset.go)));

async function loadDashboard() {
  try {
    const data = await request('/dashboard');
    $('#pendingCount').textContent = data.pendingTasks; $('#monthlyExpenses').textContent = money(data.monthlyExpenses); $('#lowStockCount').textContent = data.lowStock;
    const tasks = await request('/tasks');
    $('#dashboardTasks').innerHTML = tasks.length ? `<table class="table"><thead><tr><th>GÖREV</th><th>SON TARİH</th><th>DURUM</th></tr></thead><tbody>${tasks.slice(0,5).map(t => `<tr><td>${escapeHtml(t.title)}</td><td>${dateText(t.dueDate)}</td><td><span class="badge-status">${escapeHtml(t.status)}</span></td></tr>`).join('')}</tbody></table>` : '<div class="empty-state">Henüz görev eklenmemiş.</div>';
  } catch (e) { showNotice(e.message, 'danger'); }
}

// Keep the form reference before awaiting the request; never read event.currentTarget after await.
$('#taskForm').addEventListener('submit', async (event) => {
  event.preventDefault(); const form = event.currentTarget; const f = new FormData(form);
  try { await request('/tasks', { method: 'POST', body: JSON.stringify({ title: f.get('title'), dueDate: f.get('dueDate') || null, priority: f.get('priority') }) }); form.reset(); showNotice('Görev eklendi.'); await loadTasks(); }
  catch (e) { showNotice(e.message, 'danger'); }
});
async function loadTasks() {
  try { const items = await request('/tasks');
    $('#tasksTable').innerHTML = items.length ? `<table class="table"><thead><tr><th>GÖREV</th><th>ÖNCELİK</th><th>SON TARİH</th><th>DURUM</th><th></th></tr></thead><tbody>${items.map(t => `<tr><td><strong>${escapeHtml(t.title)}</strong><div class="text-secondary">${escapeHtml(t.description || '')}</div></td><td>${escapeHtml(t.priority)}</td><td>${dateText(t.dueDate)}</td><td><select class="form-select form-select-sm task-status" data-id="${t.id}" style="max-width:145px"><option ${t.status==='Bekliyor'?'selected':''}>Bekliyor</option><option ${t.status==='Devam Ediyor'?'selected':''}>Devam Ediyor</option><option ${t.status==='Tamamlandı'?'selected':''}>Tamamlandı</option></select></td><td><button class="action-btn delete-task" data-id="${t.id}">Sil</button></td></tr>`).join('')}</tbody></table>` : '<div class="empty-state">Henüz görev yok. Yukarıdan ilk görevi ekleyebilirsin.</div>';
    document.querySelectorAll('.task-status').forEach(el => el.addEventListener('change', async () => { try { await request(`/tasks/${el.dataset.id}/status`, { method:'PUT', body:JSON.stringify({status:el.value}) }); showNotice('Görev durumu güncellendi.'); } catch(e){showNotice(e.message,'danger');} }));
    document.querySelectorAll('.delete-task').forEach(el => el.addEventListener('click', async () => { if(!confirm('Bu görevi silmek istiyor musun?')) return; try { await request(`/tasks/${el.dataset.id}`,{method:'DELETE'}); await loadTasks(); } catch(e){showNotice(e.message,'danger');} }));
  } catch(e) { showNotice(e.message,'danger'); }
}

$('#expenseForm').addEventListener('submit', async (event) => {
  event.preventDefault(); const form = event.currentTarget; const f = new FormData(form);
  try { await request('/expenses',{method:'POST',body:JSON.stringify({title:f.get('title'),category:f.get('category'),amount:Number(f.get('amount')),expenseDate:f.get('expenseDate')})}); form.reset(); form.querySelector('[name="expenseDate"]').value = new Date().toISOString().slice(0,10); showNotice('Gider kaydedildi.'); await loadExpenses(); }
  catch(e){showNotice(e.message,'danger');}
});
async function loadExpenses(){
  try{const items=await request('/expenses');$('#expensesTable').innerHTML=items.length?`<table class="table"><thead><tr><th>AÇIKLAMA</th><th>KATEGORİ</th><th>TARİH</th><th>TUTAR</th><th></th></tr></thead><tbody>${items.map(x=>`<tr><td>${escapeHtml(x.title)}</td><td>${escapeHtml(x.category)}</td><td>${dateText(x.expenseDate)}</td><td><strong>${money(x.amount)}</strong></td><td><button class="action-btn delete-expense" data-id="${x.id}">Sil</button></td></tr>`).join('')}</tbody></table>`:'<div class="empty-state">Henüz gider kaydı yok.</div>';
  document.querySelectorAll('.delete-expense').forEach(el=>el.addEventListener('click',async()=>{if(!confirm('Gider silinsin mi?'))return;try{await request(`/expenses/${el.dataset.id}`,{method:'DELETE'});await loadExpenses();}catch(e){showNotice(e.message,'danger');}}));}catch(e){showNotice(e.message,'danger');}}

$('#inventoryForm').addEventListener('submit',async(event)=>{event.preventDefault();const form=event.currentTarget;const f=new FormData(form);try{await request('/inventory',{method:'POST',body:JSON.stringify({name:f.get('name'),quantity:Number(f.get('quantity')),unit:f.get('unit'),minimumQuantity:Number(f.get('minimumQuantity'))})});form.reset();showNotice('Ürün eklendi.');await loadInventory();}catch(e){showNotice(e.message,'danger');}});
async function loadInventory(){try{const items=await request('/inventory');$('#inventoryTable').innerHTML=items.length?`<table class="table"><thead><tr><th>ÜRÜN</th><th>MİKTAR</th><th>MİNİMUM</th><th>DURUM</th><th></th></tr></thead><tbody>${items.map(x=>`<tr><td><strong>${escapeHtml(x.name)}</strong></td><td>${x.quantity} ${escapeHtml(x.unit)}</td><td>${x.minimumQuantity} ${escapeHtml(x.unit)}</td><td>${x.quantity<=x.minimumQuantity?'<span class="low-stock">Stok az</span>':'<span class="badge-status">Yeterli</span>'}</td><td><button class="action-btn delete-item" data-id="${x.id}">Sil</button></td></tr>`).join('')}</tbody></table>`:'<div class="empty-state">Henüz stok ürünü eklenmemiş.</div>';document.querySelectorAll('.delete-item').forEach(el=>el.addEventListener('click',async()=>{if(!confirm('Ürün silinsin mi?'))return;try{await request(`/inventory/${el.dataset.id}`,{method:'DELETE'});await loadInventory();}catch(e){showNotice(e.message,'danger');}}));}catch(e){showNotice(e.message,'danger');}}

$('#calendarForm').addEventListener('submit', async (event) => {
  event.preventDefault(); const form = event.currentTarget; const f = new FormData(form);
  try { await request('/calendar', { method:'POST', body:JSON.stringify({ title:f.get('title'), eventDate:f.get('eventDate'), eventTime:f.get('eventTime') || null, description:f.get('description') || null }) }); form.reset(); form.querySelector('[name="eventDate"]').value = todayIso(); showNotice('Takvim etkinliği eklendi.'); await loadCalendar(); }
  catch(e) { showNotice(e.message, 'danger'); }
});
async function loadCalendar() {
  try { const items = await request('/calendar');
    $('#calendarList').innerHTML = items.length ? `<table class="table"><thead><tr><th>ETKİNLİK</th><th>TARİH</th><th>SAAT</th><th>AÇIKLAMA</th><th></th></tr></thead><tbody>${items.map(x=>`<tr><td><strong>${escapeHtml(x.title)}</strong></td><td>${dateText(x.eventDate)}</td><td>${escapeHtml(x.eventTime || '—')}</td><td>${escapeHtml(x.description || '—')}</td><td><button class="action-btn delete-calendar" data-id="${x.id}">Sil</button></td></tr>`).join('')}</tbody></table>` : '<div class="empty-state">Henüz takvim etkinliği yok.</div>';
    document.querySelectorAll('.delete-calendar').forEach(el=>el.addEventListener('click',async()=>{if(!confirm('Etkinlik silinsin mi?'))return;try{await request(`/calendar/${el.dataset.id}`,{method:'DELETE'});await loadCalendar();}catch(e){showNotice(e.message,'danger');}}));
  } catch(e) { showNotice(e.message, 'danger'); }
}

$('#mealForm').addEventListener('submit', async (event) => {
  event.preventDefault(); const form = event.currentTarget; const f = new FormData(form);
  try { await request('/meals', { method:'POST', body:JSON.stringify({ planDate:f.get('planDate'), mealType:f.get('mealType'), dish:f.get('dish'), notes:f.get('notes') || null }) }); form.reset(); form.querySelector('[name="planDate"]').value = todayIso(); showNotice('Yemek planı eklendi.'); await loadMeals(); }
  catch(e) { showNotice(e.message, 'danger'); }
});
async function loadMeals() {
  try { const items = await request('/meals');
    $('#mealList').innerHTML = items.length ? `<table class="table"><thead><tr><th>TARİH</th><th>ÖĞÜN</th><th>YEMEK</th><th>NOT</th><th></th></tr></thead><tbody>${items.map(x=>`<tr><td>${dateText(x.planDate)}</td><td><span class="badge-status">${escapeHtml(x.mealType)}</span></td><td><strong>${escapeHtml(x.dish)}</strong></td><td>${escapeHtml(x.notes || '—')}</td><td><button class="action-btn delete-meal" data-id="${x.id}">Sil</button></td></tr>`).join('')}</tbody></table>` : '<div class="empty-state">Henüz yemek planı oluşturulmamış.</div>';
    document.querySelectorAll('.delete-meal').forEach(el=>el.addEventListener('click',async()=>{if(!confirm('Yemek planı kaydı silinsin mi?'))return;try{await request(`/meals/${el.dataset.id}`,{method:'DELETE'});await loadMeals();}catch(e){showNotice(e.message,'danger');}}));
  } catch(e) { showNotice(e.message, 'danger'); }
}
function todayIso() { const d = new Date(); const local = new Date(d.getTime() - d.getTimezoneOffset()*60000); return local.toISOString().slice(0,10); }
$('#todayLabel').textContent = new Date().toLocaleDateString('tr-TR',{day:'numeric',month:'long',year:'numeric'});
$('#expenseForm [name="expenseDate"]').value = todayIso();
$('#calendarForm [name="eventDate"]').value = todayIso();
$('#mealForm [name="planDate"]').value = todayIso();
request('/auth/me').then(showApp).catch(showLogin);
