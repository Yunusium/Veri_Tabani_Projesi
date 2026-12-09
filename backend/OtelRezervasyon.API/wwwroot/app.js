const state = {
  token: localStorage.getItem('otel_token') || '',
  user: JSON.parse(localStorage.getItem('otel_user') || 'null'),
  odaTipleri: [],
  odalar: [],
  ekHizmetler: [],
  personeller: [],
  misafirler: [],
  charts: { gelir: null, doluluk: null }
};

const $ = (id) => document.getElementById(id);

function showToast(msg, isError = false) {
  const el = $('toast');
  el.textContent = msg;
  el.className = `toast ${isError ? 'err' : 'ok'}`;
  clearTimeout(window._toastTimer);
  window._toastTimer = setTimeout(() => el.classList.add('hidden'), 5000);
}

async function api(url, options = {}) {
  const headers = { 'Content-Type': 'application/json', ...(options.headers || {}) };
  if (state.token) headers['Authorization'] = `Bearer ${state.token}`;
  const res = await fetch(url, { ...options, headers });
  const text = await res.text();
  let data = null;
  try { data = text ? JSON.parse(text) : null; } catch { data = text; }

  if (!res.ok) {
    const errMsg = data?.hata || data?.title || (typeof data === 'string' ? data : `HTTP ${res.status}`);
    throw new Error(errMsg);
  }
  return data;
}

const fmtDate = (d) => d ? String(d).slice(0, 10) : '-';
const fmtDateTime = (d) => d ? String(d).replace('T', ' ').slice(0, 16) : '-';
const fmtMoney = (v) => `${Number(v || 0).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })} ₺`;
const badge = (v) => `<span class="badge badge-${v}">${v}</span>`;

function fillDemo(u, p) {
  $('loginUser').value = u;
  $('loginPass').value = p;
}

function setDefaultDates() {
  const today = new Date();
  const next = new Date(today);
  next.setDate(today.getDate() + 2);
  const s1 = today.toISOString().slice(0, 10);
  const s2 = next.toISOString().slice(0, 10);
  ['pubGiris', 'srGiris', 'resGiris', 'cfGiris'].forEach(id => { if ($(id)) $(id).value = s1; });
  ['pubCikis', 'srCikis', 'resCikis', 'cfCikis'].forEach(id => { if ($(id)) $(id).value = s2; });
  if ($('perTarih')) $('perTarih').value = s1;
  if ($('sezBas')) $('sezBas').value = s1;
  if ($('sezBit')) $('sezBit').value = s2;
}

async function loadPublicOdaTipleri() {
  try {
    state.odaTipleri = await api('/api/oda-tipleri');
    const opts = '<option value="">Tüm Oda Tipleri</option>' +
      state.odaTipleri.map(t => `<option value="${t.odaTipiID}">${t.tipAdi} (${t.kapasite} kişilik · ${fmtMoney(t.temelFiyat)})</option>`).join('');
    $('pubTip').innerHTML = opts;
    $('srTip').innerHTML = opts;

    const strictOpts = state.odaTipleri.map(t => `<option value="${t.odaTipiID}">${t.tipAdi}</option>`).join('');
    $('odaTipSelect').innerHTML = strictOpts;
    $('sezTipSelect').innerHTML = strictOpts;
  } catch (e) {
    console.warn(e);
  }
}

function renderTabs() {
  const rol = state.user?.rol;
  const tabs = [];
  tabs.push({ id: 'misafir-ara', label: 'Boş Oda & Rezervasyon' });
  tabs.push({ id: 'misafir-rez', label: rol === 'misafir' ? 'Rezervasyonlarım' : 'Misafir Görünümü' });
  if (rol === 'resepsiyon' || rol === 'yonetici') {
    tabs.push({ id: 'resepsiyon', label: 'Resepsiyon (Check-In / Check-Out)' });
    tabs.push({ id: 'temizlik', label: 'Oda Durumu & Temizlik' });
  }
  if (rol === 'yonetici') {
    tabs.push({ id: 'raporlar', label: 'Raporlar, Grafik & Loglar' });
    tabs.push({ id: 'yonetim', label: 'Yönetim (CRUD)' });
  }

  $('navTabs').innerHTML = tabs.map((t, i) =>
    `<button class="tab-btn ${i === 0 ? 'active' : ''}" data-tab="${t.id}" onclick="switchTab('${t.id}')">${t.label}</button>`
  ).join('');

  const defaultTab = (rol === 'resepsiyon') ? 'resepsiyon' : (rol === 'yonetici' ? 'raporlar' : 'misafir-ara');
  switchTab(defaultTab);
}

function switchTab(tabId) {
  document.querySelectorAll('.tab-btn').forEach(b => b.classList.toggle('active', b.dataset.tab === tabId));
  document.querySelectorAll('.tab-panel').forEach(p => p.classList.add('hidden'));
  $(`tab-${tabId}`)?.classList.remove('hidden');

  if (tabId === 'misafir-rez') loadMisafirData();
  if (tabId === 'resepsiyon') loadResepsiyonData();
  if (tabId === 'temizlik') loadTemizlikData();
  if (tabId === 'raporlar') loadRaporlar();
  if (tabId === 'yonetim') loadYonetimData();
}

async function initSession() {
  if (!state.token || !state.user) {
    $('authSection').classList.remove('hidden');
    $('appSection').classList.add('hidden');
    $('userInfoBox').classList.add('hidden');
    return;
  }

  $('authSection').classList.add('hidden');
  $('appSection').classList.remove('hidden');
  $('userInfoBox').classList.remove('hidden');
  $('userLabel').textContent = state.user.adSoyad || state.user.kullaniciAdi;
  $('roleBadge').textContent = state.user.rol.toUpperCase();
  renderTabs();
}


$('loginForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  try {
    const res = await api('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ kullaniciAdi: $('loginUser').value, sifre: $('loginPass').value })
    });
    state.token = res.token;
    state.user = res;
    localStorage.setItem('otel_token', res.token);
    localStorage.setItem('otel_user', JSON.stringify(res));
    showToast(`Hoş geldiniz, ${res.adSoyad || res.kullaniciAdi}`);
    await loadPublicOdaTipleri();
    await initSession();
  } catch (err) { showToast(err.message, true); }
});

$('registerForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  try {
    const res = await api('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify({
        ad: $('regAd').value,
        soyad: $('regSoyad').value,
        kimlikNo: $('regKimlik').value,
        telefon: $('regTel').value || null,
        eposta: $('regEmail').value,
        dogumTarihi: $('regDogum').value || null,
        kullaniciAdi: $('regUser').value,
        sifre: $('regPass').value
      })
    });
    state.token = res.token;
    state.user = res;
    localStorage.setItem('otel_token', res.token);
    localStorage.setItem('otel_user', JSON.stringify(res));
    showToast('Kayıt başarılı! Oturum açıldı.');
    await initSession();
  } catch (err) { showToast(err.message, true); }
});

$('btnLogout').addEventListener('click', () => {
  state.token = '';
  state.user = null;
  localStorage.removeItem('otel_token');
  localStorage.removeItem('otel_user');
  initSession();
});


async function runBosOdaSearch(giris, cikis, tipId, targetId, canBook) {
  const qs = new URLSearchParams({ giris, cikis });
  if (tipId) qs.append('odaTipiId', tipId);
  const rows = await api(`/api/odalar/bos?${qs}`);
  if (!rows.length) {
    $(targetId).innerHTML = '<p class="hint">Seçilen tarih aralığında boş oda bulunamadı.</p>';
    return;
  }
  $(targetId).innerHTML = `<table>
    <thead><tr><th>Oda No</th><th>Kat</th><th>Oda Tipi</th><th>Kapasite</th><th>Temel Fiyat</th><th>Sezonluk Toplam</th>${canBook ? '<th>İşlem</th>' : ''}</tr></thead>
    <tbody>${rows.map(r => `<tr>
      <td><strong>${r.odaNo}</strong></td><td>${r.kat}</td><td>${r.tipAdi}</td><td>${r.kapasite}</td>
      <td>${fmtMoney(r.temelFiyat)}</td><td><strong>${fmtMoney(r.tahminiToplamFiyat)}</strong></td>
      ${canBook ? `<td><button class="btn btn-success btn-sm" onclick="bookRoom(${r.odaID}, '${giris}', '${cikis}')">Rezerve Et</button></td>` : ''}
    </tr>`).join('')}</tbody></table>`;
}

$('publicSearchForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  try {
    await runBosOdaSearch($('pubGiris').value, $('pubCikis').value, $('pubTip').value, 'publicSearchResults', false);
  } catch (err) { showToast(err.message, true); }
});

$('searchForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  try {
    await runBosOdaSearch($('srGiris').value, $('srCikis').value, $('srTip').value, 'searchResults', true);
  } catch (err) { showToast(err.message, true); }
});

async function bookRoom(odaID, giris, cikis) {
  try {
    const body = {
      misafirID: state.user.misafirID || 1,
      odaID,
      girisTarihi: giris,
      cikisTarihi: cikis,
      kisiSayisi: Number($('srKisi').value || 1)
    };
    const res = await api('/api/rezervasyonlar', { method: 'POST', body: JSON.stringify(body) });
    showToast(`Rezervasyon #${res.rezervasyonId} oluşturuldu.`);
    await runBosOdaSearch(giris, cikis, $('srTip').value, 'searchResults', true);
  } catch (err) { showToast(err.message, true); }
}

$('conflictTestForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  try {
    await api('/api/rezervasyonlar', {
      method: 'POST',
      body: JSON.stringify({
        misafirID: state.user.misafirID || 1,
        odaID: Number($('cfOdaId').value),
        girisTarihi: $('cfGiris').value,
        cikisTarihi: $('cfCikis').value,
        kisiSayisi: 1
      })
    });
    showToast('Bu tarihlerde çakışma yoktu, rezervasyon oluştu. Aynı tarihi tekrar deneyin!');
  } catch (err) {
    showToast(err.message, true);
  }
});

async function loadMisafirData() {
  try {
    const [rezler, konaklamalar] = await Promise.all([
      api('/api/rezervasyonlar'),
      api('/api/konaklamalar')
    ]);
    $('misafirRezTable').innerHTML = `<table>
      <thead><tr><th>ID</th><th>Oda</th><th>Tip</th><th>Giriş</th><th>Çıkış</th><th>Kişi</th><th>Durum</th><th>İşlem</th></tr></thead>
      <tbody>${rezler.map(r => `<tr>
        <td>#${r.rezervasyonID}</td><td>${r.odaNo}</td><td>${r.tipAdi}</td>
        <td>${fmtDate(r.girisTarihi)}</td><td>${fmtDate(r.cikisTarihi)}</td><td>${r.kisiSayisi}</td>
        <td>${badge(r.durum)}</td>
        <td>${(r.durum === 'beklemede' || r.durum === 'onayli')
          ? `<button class="btn btn-danger btn-sm" onclick="cancelRez(${r.rezervasyonID})">İptal</button>` : '-'}</td>
      </tr>`).join('')}</tbody></table>`;

    $('misafirKonaklamaTable').innerHTML = `<table>
      <thead><tr><th>ID</th><th>Oda</th><th>Gerçek Giriş</th><th>Gerçek Çıkış</th><th>Ödenen</th><th>Tutar Sorgula</th></tr></thead>
      <tbody>${konaklamalar.map(k => `<tr>
        <td>#${k.konaklamaID}</td><td>${k.odaNo} (${k.tipAdi})</td>
        <td>${fmtDateTime(k.gercekGiris)}</td><td>${k.gercekCikis ? fmtDateTime(k.gercekCikis) : badge('dolu')}</td>
        <td>${fmtMoney(k.odenenTutar)}</td>
        <td><button class="btn btn-outline btn-sm" onclick="showStayTotal(${k.konaklamaID})">SP ile Hesapla</button></td>
      </tr>`).join('')}</tbody></table>`;
  } catch (err) { showToast(err.message, true); }
}

async function cancelRez(id) {
  try {
    await api(`/api/rezervasyonlar/${id}/iptal`, { method: 'PUT' });
    showToast(`Rezervasyon #${id} iptal edildi.`);
    loadMisafirData();
    if (!$('tab-resepsiyon').classList.contains('hidden')) loadResepsiyonData();
  } catch (err) { showToast(err.message, true); }
}

async function showStayTotal(konaklamaId) {
  try {
    const res = await api(`/api/konaklamalar/${konaklamaId}/tutar`);
    showToast(`Konaklama #${konaklamaId} toplam tutarı (sp_konaklama_tutari): ${fmtMoney(res.toplamTutar)}`);
  } catch (err) { showToast(err.message, true); }
}

async function loadResepsiyonData() {
  try {
    const [bugun, rezler, aktifKon, misafirler, odalar, ekHizmetler] = await Promise.all([
      api('/api/konaklamalar/bugun'),
      api('/api/rezervasyonlar'),
      api('/api/konaklamalar?sadeceAktif=true'),
      api('/api/misafirler'),
      api('/api/odalar'),
      api('/api/ek-hizmetler')
    ]);
    state.misafirler = misafirler;
    state.odalar = odalar;
    state.ekHizmetler = ekHizmetler;

    $('resMisafirId').innerHTML = misafirler.map(m => `<option value="${m.misafirID}">${m.ad} ${m.soyad} (${m.kimlikNo})</option>`).join('');
    $('resOdaId').innerHTML = odalar.map(o => `<option value="${o.odaID}">${o.odaNo} - ${o.tipAdi} (${o.durum})</option>`).join('');
    $('ekHizmetSelect').innerHTML = ekHizmetler.map(h => `<option value="${h.ekHizmetID}">${h.hizmetAdi} (${fmtMoney(h.birimFiyat)})</option>`).join('');

    $('bugunTable').innerHTML = bugun.length ? `<table>
      <thead><tr><th>İşlem</th><th>Rez</th><th>Misafir</th><th>Oda</th><th>Tarih</th></tr></thead>
      <tbody>${bugun.map(b => `<tr><td>${badge(b.islem)}</td><td>#${b.rezervasyonID}</td><td>${b.misafir}</td><td>${b.odaNo}</td><td>${fmtDate(b.tarih)}</td></tr>`).join('')}</tbody></table>`
      : '<p class="hint">Bugün için giriş/çıkış kaydı yok.</p>';

    $('allRezTable').innerHTML = `<table>
      <thead><tr><th>ID</th><th>Misafir</th><th>Oda</th><th>Giriş</th><th>Çıkış</th><th>Durum</th><th>İşlemler</th></tr></thead>
      <tbody>${rezler.slice(0, 50).map(r => `<tr>
        <td>#${r.rezervasyonID}</td><td>${r.misafirAdSoyad}</td><td>${r.odaNo} (${r.tipAdi})</td>
        <td>${fmtDate(r.girisTarihi)}</td><td>${fmtDate(r.cikisTarihi)}</td><td>${badge(r.durum)}</td>
        <td>
          ${(!r.konaklamaID && (r.durum === 'onayli' || r.durum === 'beklemede'))
            ? `<button class="btn btn-primary btn-sm" onclick="doCheckIn(${r.rezervasyonID})">Check-In</button>
               <button class="btn btn-danger btn-sm" onclick="cancelRez(${r.rezervasyonID})">İptal</button>`
            : (r.konaklamaID ? `Konaklama #${r.konaklamaID}` : '-')}
        </td>
      </tr>`).join('')}</tbody></table>`;

    $('aktifKonaklamaTable').innerHTML = aktifKon.length ? `<table>
      <thead><tr><th>Konaklama</th><th>Rez</th><th>Misafir</th><th>Oda</th><th>Giriş</th><th>Ödenen</th><th>İşlemler</th></tr></thead>
      <tbody>${aktifKon.map(k => `<tr>
        <td>#${k.konaklamaID}</td><td>#${k.rezervasyonID}</td><td>${k.misafirAdSoyad}</td><td>${k.odaNo}</td>
        <td>${fmtDateTime(k.gercekGiris)}</td><td>${fmtMoney(k.odenenTutar)}</td>
        <td>
          <button class="btn btn-outline btn-sm" onclick="openKonaklamaDetay(${k.konaklamaID})">Hizmet / Ödeme</button>
          <button class="btn btn-success btn-sm" onclick="doCheckOut(${k.rezervasyonID}, 'kart')">Check-Out (Kart)</button>
          <button class="btn btn-primary btn-sm" onclick="doCheckOut(${k.rezervasyonID}, 'nakit')">Check-Out (Nakit)</button>
          <button class="btn btn-warning btn-sm" onclick="doCheckOut(${k.rezervasyonID}, 'bitcoin')">ROLLBACK Testi (bitcoin)</button>
        </td>
      </tr>`).join('')}</tbody></table>` : '<p class="hint">Şu anda aktif (açık) konaklama yok.</p>';
  } catch (err) { showToast(err.message, true); }
}

$('resRezForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  try {
    const res = await api('/api/rezervasyonlar', {
      method: 'POST',
      body: JSON.stringify({
        misafirID: Number($('resMisafirId').value),
        odaID: Number($('resOdaId').value),
        girisTarihi: $('resGiris').value,
        cikisTarihi: $('resCikis').value,
        kisiSayisi: Number($('resKisi').value),
        durum: $('resDurum').value
      })
    });
    showToast(`Rezervasyon #${res.rezervasyonId} oluşturuldu.`);
    loadResepsiyonData();
  } catch (err) { showToast(err.message, true); }
});

async function doCheckIn(rezId) {
  try {
    const res = await api('/api/konaklamalar/checkin', { method: 'POST', body: JSON.stringify({ rezervasyonID: rezId }) });
    showToast(res.mesaj);
    loadResepsiyonData();
  } catch (err) { showToast(err.message, true); }
}

async function doCheckOut(rezId, odemeTuru) {
  try {
    const res = await api('/api/konaklamalar/checkout', {
      method: 'POST',
      body: JSON.stringify({ rezervasyonID: rezId, odemeTuru })
    });
    showToast(res.mesaj);
    $('hizmetModalCard').classList.add('hidden');
    loadResepsiyonData();
  } catch (err) { showToast(err.message, true); }
}

async function openKonaklamaDetay(konaklamaId) {
  $('seciliKonaklamaId').textContent = konaklamaId;
  $('hizmetModalCard').classList.remove('hidden');
  try {
    const [hizmetler, odemeler, tutar] = await Promise.all([
      api(`/api/konaklamalar/${konaklamaId}/hizmetler`),
      api(`/api/konaklamalar/${konaklamaId}/odemeler`),
      api(`/api/konaklamalar/${konaklamaId}/tutar`)
    ]);
    $('konaklamaDetayBox').innerHTML = `
      <p><strong>Toplam Hesaplanan Tutar (<code>sp_konaklama_tutari</code>):</strong> ${fmtMoney(tutar.toplamTutar)}</p>
      <p><strong>Ek Hizmetler:</strong> ${hizmetler.map(h => `${h.hizmetAdi} x${h.adet} (${fmtMoney(h.birimFiyat * h.adet)})`).join(', ') || 'Yok'}</p>
      <p><strong>Alınan Ödemeler:</strong> ${odemeler.map(o => `${fmtMoney(o.tutar)} [${o.odemeTuru}]`).join(', ') || 'Henüz yok'}</p>`;
  } catch (err) { showToast(err.message, true); }
}

$('addHizmetForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  const id = Number($('seciliKonaklamaId').textContent);
  try {
    await api(`/api/konaklamalar/${id}/hizmet`, {
      method: 'POST',
      body: JSON.stringify({ ekHizmetID: Number($('ekHizmetSelect').value), adet: Number($('ekHizmetAdet').value) })
    });
    showToast('Ek hizmet eklendi.');
    openKonaklamaDetay(id);
  } catch (err) { showToast(err.message, true); }
});

$('addOdemeForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  const id = Number($('seciliKonaklamaId').textContent);
  try {
    await api('/api/konaklamalar/odeme', {
      method: 'POST',
      body: JSON.stringify({ konaklamaID: id, tutar: Number($('kismiTutar').value), odemeTuru: $('kismiTur').value })
    });
    showToast('Kısmi ödeme kaydedildi.');
    openKonaklamaDetay(id);
    loadResepsiyonData();
  } catch (err) { showToast(err.message, true); }
});


async function loadTemizlikData() {
  try {
    const [durumlar, kayitlar, personeller] = await Promise.all([
      api('/api/odalar/durum-ozeti'),
      api('/api/temizlik'),
      api('/api/personel')
    ]);
    $('temOdaId').innerHTML = durumlar.map(o => `<option value="${o.odaID}">${o.odaNo} (${o.durum})</option>`).join('');
    $('temPerId').innerHTML = personeller.map(p => `<option value="${p.personelID}">${p.ad} ${p.soyad} (${p.gorev})</option>`).join('');

    $('odaDurumBoard').innerHTML = durumlar.map(o => `<div class="room-card">
      <h4>Oda ${o.odaNo} · ${badge(o.durum)}</h4>
      <small>Kat ${o.kat} · ${o.tipAdi}</small><br/>
      <small>Son Temizlik: ${fmtDateTime(o.sonTemizlik)}</small>
      <div style="margin-top:8px; display:flex; gap:4px; flex-wrap:wrap;">
        <button class="btn btn-outline btn-sm" onclick="setOdaDurum(${o.odaID}, 'bos')">boş</button>
        <button class="btn btn-outline btn-sm" onclick="setOdaDurum(${o.odaID}, 'bakimda')">bakım</button>
      </div>
    </div>`).join('');

    $('temizlikTable').innerHTML = `<table>
      <thead><tr><th>ID</th><th>Oda</th><th>Görevli</th><th>Tarih</th><th>Durum</th><th></th></tr></thead>
      <tbody>${kayitlar.slice(0, 30).map(t => `<tr>
        <td>#${t.temizlikKaydiID}</td><td>${t.odaNo}</td><td>${t.personelAdSoyad}</td>
        <td>${fmtDateTime(t.tarih)}</td><td>${badge(t.durum)}</td>
        <td>${t.durum === 'bekliyor' ? `<button class="btn btn-success btn-sm" onclick="tamamlaTemizlik(${t.temizlikKaydiID})">Tamamla</button>` : '-'}</td>
      </tr>`).join('')}</tbody></table>`;
  } catch (err) { showToast(err.message, true); }
}

async function setOdaDurum(odaId, durum) {
  try {
    await api(`/api/odalar/${odaId}/durum`, { method: 'PUT', body: JSON.stringify({ durum }) });
    showToast(`Oda durumu '${durum}' olarak güncellendi.`);
    loadTemizlikData();
  } catch (err) { showToast(err.message, true); }
}

$('temizlikForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  try {
    await api('/api/temizlik', {
      method: 'POST',
      body: JSON.stringify({ odaID: Number($('temOdaId').value), personelID: Number($('temPerId').value), durum: $('temDurum').value })
    });
    showToast('Temizlik kaydı eklendi.');
    loadTemizlikData();
  } catch (err) { showToast(err.message, true); }
});

async function tamamlaTemizlik(id) {
  try {
    await api(`/api/temizlik/${id}/tamamla`, { method: 'PUT' });
    showToast('Temizlik tamamlandı.');
    loadTemizlikData();
  } catch (err) { showToast(err.message, true); }
}

async function loadRaporlar() {
  const yil = Number($('rapYil').value || 2026);
  const ay = Number($('rapAy').value || 8);
  try {
    const [aylik, yillik, loglar, bildirimler] = await Promise.all([
      api(`/api/raporlar/aylik?yil=${yil}&ay=${ay}`),
      api(`/api/raporlar/yillik-grafik?yil=${yil}`),
      api('/api/raporlar/loglar?limit=50'),
      api('/api/raporlar/bildirimler')
    ]);

    $('aylikKpiGrid').innerHTML = `
      <div class="kpi"><span>Dönem</span><strong>${aylik.ay}.${aylik.yil}</strong></div>
      <div class="kpi"><span>Dolu / Kapasite Gece</span><strong>${aylik.doluGece} / ${aylik.kapasiteGece}</strong></div>
      <div class="kpi"><span>Doluluk Oranı</span><strong>%${aylik.dolulukOrani}</strong></div>
      <div class="kpi"><span>Toplam Gelir</span><strong>${fmtMoney(aylik.gelir)}</strong></div>`;

    const labels = yillik.map(x => `${x.ay}. Ay`);
    if (state.charts.gelir) state.charts.gelir.destroy();
    if (state.charts.doluluk) state.charts.doluluk.destroy();

    if (window.Chart) {
      state.charts.gelir = new Chart($('gelirChart'), {
        type: 'bar',
        data: { labels, datasets: [{ label: 'Gelir (TL)', data: yillik.map(x => x.gelir), backgroundColor: '#2563eb' }] }
      });
      state.charts.doluluk = new Chart($('dolulukChart'), {
        type: 'line',
        data: { labels, datasets: [{ label: 'Doluluk (%)', data: yillik.map(x => x.dolulukOrani), borderColor: '#059669', tension: 0.25 }] }
      });
    }

    $('logTable').innerHTML = `<table>
      <thead><tr><th>ID</th><th>Tablo</th><th>Tür</th><th>Kayıt</th><th>Yeni Değer</th><th>Zaman</th></tr></thead>
      <tbody>${loglar.map(l => `<tr>
        <td>#${l.islemLogID}</td><td>${l.tabloAdi}</td><td>${l.islemTuru}</td><td>${l.kayitID}</td>
        <td>${l.yeniDeger || '-'}</td><td>${fmtDateTime(l.islemZamani)}</td>
      </tr>`).join('')}</tbody></table>`;

    $('bildirimTable').innerHTML = bildirimler.length ? `<table>
      <thead><tr><th>Alıcı</th><th>Konu</th><th>Durum</th><th>Zaman</th></tr></thead>
      <tbody>${bildirimler.map(b => `<tr><td>${b.aliciEposta}</td><td>${b.konu}</td><td>${b.durum}</td><td>${fmtDateTime(b.gonderimZamani)}</td></tr>`).join('')}</tbody></table>`
      : '<p class="hint">Henüz e-posta bildirimi tetiklenmedi (yeni rezervasyon veya iptal oluşturun).</p>';
  } catch (err) { showToast(err.message, true); }
}

$('raporForm').addEventListener('submit', (e) => { e.preventDefault(); loadRaporlar(); });


async function loadYonetimData() {
  try {
    await loadPublicOdaTipleri();
    const [odalar, sezonlar, hizmetler, personeller] = await Promise.all([
      api('/api/odalar'),
      api('/api/sezon-fiyatlari'),
      api('/api/ek-hizmetler'),
      api('/api/personel')
    ]);

    $('odaTipiTable').innerHTML = `<table><thead><tr><th>Tip</th><th>Kapasite</th><th>Temel Fiyat</th><th>İşlem</th></tr></thead>
      <tbody>${state.odaTipleri.map(t => `<tr><td>${t.tipAdi}</td><td>${t.kapasite}</td><td>${fmtMoney(t.temelFiyat)}</td>
      <td>
        <button class="btn btn-outline btn-sm" onclick="editOdaTipi(${t.odaTipiID}, '${t.tipAdi}', ${t.kapasite}, ${t.temelFiyat}, '${(t.aciklama || '').replace(/'/g, '')}')">Düzenle</button>
        <button class="btn btn-danger btn-sm" onclick="delItem('/api/oda-tipleri/${t.odaTipiID}')">Sil</button>
      </td></tr>`).join('')}</tbody></table>`;

    $('odaCrudTable').innerHTML = `<table><thead><tr><th>Oda No</th><th>Kat</th><th>Tip</th><th>Durum</th><th>İşlem</th></tr></thead>
      <tbody>${odalar.map(o => `<tr><td>${o.odaNo}</td><td>${o.kat}</td><td>${o.tipAdi}</td><td>${badge(o.durum)}</td>
      <td>
        <button class="btn btn-outline btn-sm" onclick="editOda(${o.odaID}, ${o.odaTipiID}, '${o.odaNo}', ${o.kat}, '${o.durum}')">Düzenle</button>
        <button class="btn btn-danger btn-sm" onclick="delItem('/api/odalar/${o.odaID}')">Sil</button>
      </td></tr>`).join('')}</tbody></table>`;

    $('sezonTable').innerHTML = `<table><thead><tr><th>Tip</th><th>Başlangıç</th><th>Bitiş</th><th>Fiyat</th><th>İşlem</th></tr></thead>
      <tbody>${sezonlar.map(s => `<tr><td>${s.tipAdi}</td><td>${fmtDate(s.baslangicTarihi)}</td><td>${fmtDate(s.bitisTarihi)}</td><td>${fmtMoney(s.gecelikFiyat)}</td>
      <td>
        <button class="btn btn-outline btn-sm" onclick="editSezon(${s.sezonFiyatiID}, ${s.odaTipiID}, '${fmtDate(s.baslangicTarihi)}', '${fmtDate(s.bitisTarihi)}', ${s.gecelikFiyat})">Düzenle</button>
        <button class="btn btn-danger btn-sm" onclick="delItem('/api/sezon-fiyatlari/${s.sezonFiyatiID}')">Sil</button>
      </td></tr>`).join('')}</tbody></table>`;

    $('hizmetCrudTable').innerHTML = `<table><thead><tr><th>Hizmet</th><th>Fiyat</th><th>İşlem</th></tr></thead>
      <tbody>${hizmetler.map(h => `<tr><td>${h.hizmetAdi}</td><td>${fmtMoney(h.birimFiyat)}</td>
      <td>
        <button class="btn btn-outline btn-sm" onclick="editHizmet(${h.ekHizmetID}, '${h.hizmetAdi}', ${h.birimFiyat})">Düzenle</button>
        <button class="btn btn-danger btn-sm" onclick="delItem('/api/ek-hizmetler/${h.ekHizmetID}')">Sil</button>
      </td></tr>`).join('')}</tbody></table>`;

    $('personelTable').innerHTML = `<table><thead><tr><th>Ad Soyad</th><th>Görev</th><th>İşe Giriş</th><th>İşlem</th></tr></thead>
      <tbody>${personeller.map(p => `<tr><td>${p.ad} ${p.soyad}</td><td>${p.gorev}</td><td>${fmtDate(p.iseGirisTarihi)}</td>
      <td>
        <button class="btn btn-outline btn-sm" onclick="editPersonel(${p.personelID}, '${p.ad}', '${p.soyad}', '${p.gorev}', '${fmtDate(p.iseGirisTarihi)}')">Düzenle</button>
        <button class="btn btn-danger btn-sm" onclick="delItem('/api/personel/${p.personelID}')">Sil</button>
      </td></tr>`).join('')}</tbody></table>`;
  } catch (err) { showToast(err.message, true); }
}

async function delItem(url) {
  try {
    await api(url, { method: 'DELETE' });
    showToast('Kayıt silindi.');
    loadYonetimData();
  } catch (err) { showToast(err.message, true); }
}

async function editOdaTipi(id, ad, kap, fiyat, aciklama) {
  const yeniFiyat = prompt(`"${ad}" için yeni temel fiyat:`, fiyat);
  if (yeniFiyat === null) return;
  try {
    await api(`/api/oda-tipleri/${id}`, {
      method: 'PUT',
      body: JSON.stringify({ tipAdi: ad, kapasite: kap, temelFiyat: Number(yeniFiyat), aciklama })
    });
    showToast('Oda tipi güncellendi.');
    loadYonetimData();
  } catch (err) { showToast(err.message, true); }
}

async function editOda(id, tipId, no, kat, durum) {
  const yeniDurum = prompt(`Oda ${no} için yeni durum (bos / dolu / temizlikte / bakimda):`, durum);
  if (yeniDurum === null) return;
  try {
    await api(`/api/odalar/${id}`, {
      method: 'PUT',
      body: JSON.stringify({ odaTipiID: tipId, odaNo: no, kat, durum: yeniDurum })
    });
    showToast('Oda güncellendi.');
    loadYonetimData();
  } catch (err) { showToast(err.message, true); }
}

async function editSezon(id, tipId, bas, bit, fiyat) {
  const yeniFiyat = prompt(`Sezon fiyatı (${bas} - ${bit}) için yeni gecelik fiyat:`, fiyat);
  if (yeniFiyat === null) return;
  try {
    await api(`/api/sezon-fiyatlari/${id}`, {
      method: 'PUT',
      body: JSON.stringify({ odaTipiID: tipId, baslangicTarihi: bas, bitisTarihi: bit, gecelikFiyat: Number(yeniFiyat) })
    });
    showToast('Sezon fiyatı güncellendi.');
    loadYonetimData();
  } catch (err) { showToast(err.message, true); }
}

async function editHizmet(id, ad, fiyat) {
  const yeniFiyat = prompt(`"${ad}" için yeni birim fiyat:`, fiyat);
  if (yeniFiyat === null) return;
  try {
    await api(`/api/ek-hizmetler/${id}`, {
      method: 'PUT',
      body: JSON.stringify({ hizmetAdi: ad, birimFiyat: Number(yeniFiyat) })
    });
    showToast('Ek hizmet güncellendi.');
    loadYonetimData();
  } catch (err) { showToast(err.message, true); }
}

async function editPersonel(id, ad, soyad, gorev, tarih) {
  const yeniGorev = prompt(`${ad} ${soyad} için yeni görev (resepsiyon / kat_gorevlisi / yonetici):`, gorev);
  if (yeniGorev === null) return;
  try {
    await api(`/api/personel/${id}`, {
      method: 'PUT',
      body: JSON.stringify({ ad, soyad, gorev: yeniGorev, iseGirisTarihi: tarih })
    });
    showToast('Personel güncellendi.');
    loadYonetimData();
  } catch (err) { showToast(err.message, true); }
}

$('odaTipiForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  try {
    await api('/api/oda-tipleri', {
      method: 'POST',
      body: JSON.stringify({ tipAdi: $('otAd').value, kapasite: Number($('otKap').value), temelFiyat: Number($('otFiyat').value), aciklama: $('otAciklama').value })
    });
    showToast('Oda tipi eklendi.');
    loadYonetimData();
  } catch (err) { showToast(err.message, true); }
});

$('odaForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  try {
    await api('/api/odalar', {
      method: 'POST',
      body: JSON.stringify({ odaTipiID: Number($('odaTipSelect').value), odaNo: $('odaNoInput').value, kat: Number($('odaKatInput').value) })
    });
    showToast('Oda eklendi.');
    loadYonetimData();
  } catch (err) { showToast(err.message, true); }
});

$('sezonForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  try {
    await api('/api/sezon-fiyatlari', {
      method: 'POST',
      body: JSON.stringify({ odaTipiID: Number($('sezTipSelect').value), baslangicTarihi: $('sezBas').value, bitisTarihi: $('sezBit').value, gecelikFiyat: Number($('sezFiyat').value) })
    });
    showToast('Sezon fiyatı eklendi.');
    loadYonetimData();
  } catch (err) { showToast(err.message, true); }
});

$('hizmetCrudForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  try {
    await api('/api/ek-hizmetler', {
      method: 'POST',
      body: JSON.stringify({ hizmetAdi: $('hizAd').value, birimFiyat: Number($('hizFiyat').value) })
    });
    showToast('Ek hizmet eklendi.');
    loadYonetimData();
  } catch (err) { showToast(err.message, true); }
});

$('personelForm').addEventListener('submit', async (e) => {
  e.preventDefault();
  try {
    await api('/api/personel', {
      method: 'POST',
      body: JSON.stringify({
        ad: $('perAd').value,
        soyad: $('perSoyad').value,
        gorev: $('perGorev').value,
        iseGirisTarihi: $('perTarih').value,
        kullaniciAdi: $('perKadi').value || null,
        sifre: $('perSifre').value || null
      })
    });
    showToast('Personel eklendi.');
    loadYonetimData();
  } catch (err) { showToast(err.message, true); }
});

setDefaultDates();
loadPublicOdaTipleri();
initSession();
