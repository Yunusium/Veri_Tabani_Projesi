function sGiris(kap) {
  const k = el("input", { required: "", autocomplete: "username" });
  const s = el("input", { type: "password", required: "", autocomplete: "current-password" });
  const btn = el("button", { type: "submit" }, "Giriş yap");
  const form = el("form", {
    onsubmit: (e) => {
      e.preventDefault();
      calistir(btn, async () => oturumAc(await Api.post("/api/auth/login", { kullaniciAdi: k.value.trim(), sifre: s.value })));
    },
  }, alan("Kullanıcı adı", k), alan("Şifre", s), btn);
  kap.append(el("section", { class: "kart dar" }, el("h2", {}, "Giriş"), form,
    el("p", { class: "not" }, "Hesabınız yok mu? ", el("a", { href: "#/kayit" }, "Kayıt olun"))));
}

function sKayit(kap) {
  const tanim = [["ad", "Ad", "text"], ["soyad", "Soyad", "text"], ["kimlikNo", "TC Kimlik No (11 hane)", "text"],
    ["telefon", "Telefon", "tel"], ["eposta", "E-posta", "email"], ["dogumTarihi", "Doğum tarihi", "date"],
    ["kullaniciAdi", "Kullanıcı adı", "text"], ["sifre", "Şifre (en az 6 karakter)", "password"]];
  const zorunsuz = ["telefon", "dogumTarihi"];
  const girdiler = {};
  const form = el("form");
  for (const [ad, etiket, tur] of tanim) {
    const ozellik = { type: tur };
    if (!zorunsuz.includes(ad)) ozellik.required = "";
    if (ad === "kimlikNo") { ozellik.pattern = "[0-9]{11}"; ozellik.maxlength = "11"; }
    if (ad === "sifre") ozellik.minlength = "6";
    girdiler[ad] = el("input", ozellik);
    form.append(alan(etiket, girdiler[ad]));
  }
  const btn = el("button", { type: "submit" }, "Kayıt ol");
  form.append(btn);
  form.addEventListener("submit", (e) => {
    e.preventDefault();
    const govde = {};
    for (const ad of Object.keys(girdiler)) govde[ad] = girdiler[ad].value.trim() || null;
    calistir(btn, async () => oturumAc(await Api.post("/api/auth/register", govde)));
  });
  kap.append(el("section", { class: "kart dar" }, el("h2", {}, "Misafir kaydı"), form,
    el("p", { class: "not" }, "Zaten hesabınız var mı? ", el("a", { href: "#/giris" }, "Giriş yapın"))));
}

async function sOdaAra(kap) {
  let secili = null;
  const giris = el("input", { type: "date", value: bugunISO(0), min: bugunISO(0) });
  const cikis = el("input", { type: "date", value: bugunISO(1), min: bugunISO(1) });
  const tip = el("select", {}, el("option", { value: "0" }, "Tümü"));
  const sonuc = el("div");
  const panel = el("div");
  const ara = el("button", { type: "button" }, "Ara");

  try {
    for (const t of await Api.get("/api/oda-tipleri")) tip.append(el("option", { value: t.odaTipiID }, t.tipAdi));
  } catch (e) { toast(e.message, true); }

  // Personel, rezervasyonu seçtiği misafir adına açar.
  const personel = Oturum.rol !== "misafir";
  const misafir = el("select");
  if (personel) {
    try {
      for (const k of await Api.get("/api/misafirler")) misafir.append(el("option", { value: k.misafirID }, k.ad + " " + k.soyad + " (" + k.kimlikNo + ")"));
    } catch (e) { toast(e.message, true); }
  }

  function rezervasyonPaneli(oda) {
    secili = oda;
    const kisi = el("input", { type: "number", min: "1", max: String(oda.kapasite), value: "1" });
    const olustur = el("button", { type: "button" }, "Rezervasyonu oluştur");
    olustur.addEventListener("click", () => calistir(olustur, async () => {
      await Api.post("/api/rezervasyonlar", { odaID: secili.odaID, girisTarihi: giris.value, cikisTarihi: cikis.value, kisiSayisi: parseInt(kisi.value, 10), misafirID: personel ? Number(misafir.value) : null });
      toast("Rezervasyon oluşturuldu.");
      location.hash = personel ? "#/rezervasyonlar" : "#/rezervasyonlarim";
    }));
    panel.replaceChildren(el("section", { class: "kart" },
      el("h2", {}, "Rezervasyon: oda " + oda.odaNo + " (" + oda.tipAdi + ")"),
      el("div", { class: "ozet" },
        el("div", {}, "Giriş", el("strong", {}, tarih(giris.value))),
        el("div", {}, "Çıkış", el("strong", {}, tarih(cikis.value))),
        el("div", {}, "Tahmini toplam", el("strong", {}, para(oda.tahminiToplamFiyat)))),
      el("div", { class: "satir" }, alan("Kişi sayısı (en fazla " + oda.kapasite + ")", kisi), personel ? alan("Misafir", misafir) : null, olustur)));
    panel.scrollIntoView({ behavior: "smooth", block: "center" });
  }

  ara.addEventListener("click", () => calistir(ara, async () => {
    panel.replaceChildren();
    if (cikis.value <= giris.value) throw new Error("Çıkış tarihi giriş tarihinden sonra olmalıdır.");
    const liste = await Api.get("/api/odalar/bos?giris=" + giris.value + "&cikis=" + cikis.value + "&odaTipiId=" + tip.value);
    sonuc.replaceChildren(!liste.length ? el("p", { class: "bos" }, "Bu tarihlerde boş oda yok.")
      : el("div", { class: "oda-izgara" }, liste.map((o, i) =>
        el("article", { class: "oda-karti", style: "animation-delay:" + Math.min(i, 10) * 60 + "ms" },
          el("div", { class: "oda-gorsel " + (["standart", "deluxe", "suit"].includes(o.tipAdi) ? o.tipAdi : "") },
            el("span", { class: "oda-no" }, o.odaNo)),
          el("div", { class: "oda-bilgi" },
            el("h3", {}, o.tipAdi + " oda"),
            el("p", { class: "not" }, "Kat " + o.kat + " · " + o.kapasite + " kişilik"),
            el("p", { class: "fiyat" }, para(o.tahminiToplamFiyat), el("small", {}, " toplam")),
            el("button", { type: "button", onclick: () => rezervasyonPaneli(o) }, "Rezervasyon yap"))))));
  }));

  kap.append(
    el("section", { class: "kart" }, el("h2", {}, "Boş oda ara"),
      el("div", { class: "satir" }, alan("Giriş", giris), alan("Çıkış", cikis), alan("Oda tipi", tip), ara), sonuc),
    panel);
}

async function sRezervasyonlarim(kap) {
  const kutu = el("div");
  kap.append(el("section", { class: "kart" }, el("h2", {}, "Rezervasyonlarım"), kutu));
  async function yukle() {
    try {
      const liste = await Api.get("/api/rezervasyonlar");
      kutu.replaceChildren(tablo(["#", "Oda", "Tip", "Giriş", "Çıkış", "Kişi", "Durum", ""],
        liste.map((r) => {
          const iptalEdilebilir = (r.durum === "beklemede" || r.durum === "onayli") && !r.konaklamaID;
          const btn = el("button", { class: "kucuk tehlike", type: "button" }, "İptal");
          btn.addEventListener("click", () => {
            if (!confirm("Rezervasyon #" + r.rezervasyonID + " iptal edilsin mi?")) return;
            calistir(btn, async () => { await Api.put("/api/rezervasyonlar/" + r.rezervasyonID + "/iptal"); toast("Rezervasyon iptal edildi."); await yukle(); });
          });
          return [r.rezervasyonID, r.odaNo, r.tipAdi, tarih(r.girisTarihi), tarih(r.cikisTarihi), r.kisiSayisi, rozet(r.durum), iptalEdilebilir ? btn : ""];
        })));
    } catch (e) { kutu.replaceChildren(el("p", { class: "hata-yazi" }, e.message)); }
  }
  await yukle();
}

async function sKonaklamalarim(kap) {
  const kutu = el("div");
  const detay = el("div");
  kap.append(el("section", { class: "kart" }, el("h2", {}, "Konaklamalarım"), kutu), detay);

  async function detayGoster(k) {
    const [tutar, hizmetler, odemeler] = await Promise.all([
      Api.get("/api/konaklamalar/" + k.konaklamaID + "/tutar"),
      Api.get("/api/konaklamalar/" + k.konaklamaID + "/hizmetler"),
      Api.get("/api/konaklamalar/" + k.konaklamaID + "/odemeler")]);
    const odenen = odemeler.reduce((t, o) => t + o.tutar, 0);
    detay.replaceChildren(el("section", { class: "kart" },
      el("h2", {}, "Oda " + k.odaNo + " detayı"),
      el("div", { class: "ozet" },
        el("div", {}, "Toplam tutar", el("strong", {}, para(tutar.toplamTutar))),
        el("div", {}, "Ödenen", el("strong", {}, para(odenen))),
        el("div", {}, "Kalan", el("strong", {}, para(Math.max(tutar.toplamTutar - odenen, 0))))),
      el("h3", {}, "Ek hizmetler"),
      tablo(["Hizmet", "Adet", "Birim fiyat", "Tarih"], hizmetler.map((h) => [h.hizmetAdi, h.adet, para(h.birimFiyat), tarih(h.tarih)])),
      el("h3", {}, "Ödemeler"),
      tablo(["Tarih", "Tür", "Tutar"], odemeler.map((o) => [tarihSaat(o.odemeTarihi), o.odemeTuru, para(o.tutar)]))));
  }

  try {
    const liste = await Api.get("/api/konaklamalar");
    kutu.replaceChildren(tablo(["Oda", "Tip", "Planlanan", "Gerçek giriş", "Gerçek çıkış", ""],
      liste.map((k) => {
        const btn = el("button", { class: "kucuk", type: "button" }, "Detay");
        btn.addEventListener("click", () => calistir(btn, () => detayGoster(k)));
        return [k.odaNo, k.tipAdi, tarih(k.planlananGiris) + " - " + tarih(k.planlananCikis), tarihSaat(k.gercekGiris),
          k.gercekCikis ? tarihSaat(k.gercekCikis) : "Devam ediyor", btn];
      })));
  } catch (e) { kutu.replaceChildren(el("p", { class: "hata-yazi" }, e.message)); }
}
