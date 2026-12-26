// Güvenlik: sunucudan gelen hiçbir veri innerHTML ile yazılmaz; her şey metin düğümü olarak eklenir (XSS'e karşı).
function el(etiket, ozellikler, ...cocuklar) {
  const e = document.createElement(etiket);
  for (const [k, v] of Object.entries(ozellikler || {})) {
    if (k.startsWith("on")) e.addEventListener(k.slice(2), v);
    else if (k === "class") e.className = v;
    else if (k === "value") e.value = v;
    else e.setAttribute(k, v);
  }
  for (const c of cocuklar.flat()) {
    if (c !== null && c !== undefined && c !== false) e.append(c instanceof Node ? c : String(c));
  }
  return e;
}

function toast(mesaj, hata) {
  const t = el("div", { class: "toast " + (hata ? "hata" : "ok") }, mesaj);
  document.body.append(t);
  setTimeout(() => t.remove(), 4500);
}

const tarih = (s) => (s ? s.slice(8, 10) + "." + s.slice(5, 7) + "." + s.slice(0, 4) : "");
const tarihSaat = (s) => (s ? tarih(s) + " " + s.slice(11, 16) : "");
const para = (n) => Number(n || 0).toLocaleString("tr-TR", { minimumFractionDigits: 2 }) + " ₺";

function bugunISO(gunEkle) {
  const d = new Date();
  d.setDate(d.getDate() + (gunEkle || 0));
  return new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 10);
}

const ROZETLER = { beklemede: "sari", onayli: "yesil", iptal: "kirmizi", tamamlandi: "gri",
  bos: "yesil", dolu: "kirmizi", temizlikte: "sari", bakimda: "gri", bekliyor: "sari" };
const rozet = (durum) => el("span", { class: "rozet " + (ROZETLER[durum] || "gri") }, durum);

function tablo(basliklar, satirlar) {
  if (!satirlar.length) return el("p", { class: "bos" }, "Kayıt yok.");
  return el("div", { class: "tablo-kap" },
    el("table", {},
      el("thead", {}, el("tr", {}, basliklar.map((b) => el("th", {}, b)))),
      el("tbody", {}, satirlar.map((s) => el("tr", {}, s.map((h) => el("td", {}, h))))))
  );
}

const alan = (etiket, girdi) => el("label", {}, etiket, girdi);

// Düğmeyi işlem boyunca kilitler, hatayı kullanıcıya gösterir.
async function calistir(dugme, islem) {
  dugme.disabled = true;
  try { await islem(); } catch (e) { toast(e.message, true); } finally { dugme.disabled = false; }
}
