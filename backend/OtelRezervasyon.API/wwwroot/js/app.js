const Oturum = { token: null, rol: null, ad: null };

// Menüde görünen sayfalar rol bazlıdır. Bu yalnızca görünüm içindir; asıl yetki kontrolü sunucudadır.
const SAYFALAR = {
  giris: { acik: true, goster: sGiris },
  kayit: { acik: true, goster: sKayit },
  bugun: { roller: ["resepsiyon", "yonetici"], menu: "Bugün", goster: sBugun },
  "oda-ara": { roller: ["misafir", "resepsiyon", "yonetici"], menu: "Oda Ara", goster: sOdaAra },
  rezervasyonlarim: { roller: ["misafir"], menu: "Rezervasyonlarım", goster: sRezervasyonlarim },
  konaklamalarim: { roller: ["misafir"], menu: "Konaklamalarım", goster: sKonaklamalarim },
  rezervasyonlar: { roller: ["resepsiyon", "yonetici"], menu: "Rezervasyonlar", goster: sRezervasyonlar },
  konaklamalar: { roller: ["resepsiyon", "yonetici"], menu: "Konaklamalar", goster: sKonaklamalar },
  misafirler: { roller: ["resepsiyon", "yonetici"], menu: "Misafirler", goster: sMisafirler },
  temizlik: { roller: ["resepsiyon", "yonetici"], menu: "Temizlik", goster: sTemizlik },
  odalar: { roller: ["resepsiyon", "yonetici"], menu: "Odalar", goster: sOdalar },
  raporlar: { roller: ["yonetici"], menu: "Raporlar", goster: sRaporlar },
  personel: { roller: ["yonetici"], menu: "Personel", goster: sPersonel },
  fiyatlar: { roller: ["yonetici"], menu: "Fiyatlar", goster: sFiyatlar },
};

const varsayilanSayfa = () => (Oturum.rol === "misafir" ? "oda-ara" : "bugun");

function oturumAc(v) {
  Api.setToken(v.token);
  Oturum.token = v.token;
  Oturum.rol = v.rol;
  Oturum.ad = v.adSoyad || v.kullaniciAdi;
  Oturum.personelID = v.personelID;
  gitHash("#/" + varsayilanSayfa());
}

function cikis() {
  Api.setToken(null);
  Oturum.token = Oturum.rol = Oturum.ad = null;
  gitHash("#/giris");
}

// Hash zaten aynıysa hashchange tetiklenmez, o durumda sayfayı elle çiz.
function gitHash(hedef) {
  if (location.hash === hedef) yonlendir();
  else location.hash = hedef;
}
Api.onYetkisiz = () => { cikis(); toast("Oturum sona erdi, yeniden giriş yapın.", true); };

function menuCiz(aktif) {
  const nav = document.getElementById("menu");
  const kisi = document.getElementById("kullanici");
  nav.replaceChildren();
  kisi.replaceChildren();
  if (!Oturum.token) return;
  for (const [ad, s] of Object.entries(SAYFALAR)) {
    if (s.menu && s.roller.includes(Oturum.rol)) {
      nav.append(el("a", { href: "#/" + ad, class: ad === aktif ? "aktif" : "" }, s.menu));
    }
  }
  const cikisDugmesi = el("button", { class: "kucuk ikincil", type: "button" }, "Çıkış");
  cikisDugmesi.addEventListener("click", cikis);
  kisi.append(Oturum.ad + " (" + Oturum.rol + ")", cikisDugmesi);
}

function yonlendir() {
  const ad = location.hash.replace(/^#\//, "");
  const s = SAYFALAR[ad];
  let hedef = ad;
  if (!Oturum.token) {
    if (!s || !s.acik) hedef = "giris";
  } else if (!s || s.acik || !s.roller.includes(Oturum.rol)) {
    hedef = varsayilanSayfa();
  }
  if (hedef !== ad) { location.hash = "#/" + hedef; return; }
  menuCiz(ad);
  const kap = document.getElementById("icerik");
  kap.replaceChildren();
  s.goster(kap);
}

window.addEventListener("hashchange", yonlendir);
yonlendir();
