function dugme(yazi, islem, sinif) {
  const b = el("button", { type: "button", class: "kucuk " + (sinif || "") }, yazi);
  b.addEventListener("click", () => calistir(b, islem));
  return b;
}
const odemeTuru = () => el("select", {}, el("option", { value: "nakit" }, "nakit"), el("option", { value: "kart" }, "kart"));

// Başlıklı bir kart açar; yukle() içeriği (yeniden) çizer.
async function liste(kap, baslik, ciz, ...ust) {
  const kutu = el("div");
  kap.append(el("section", { class: "kart" }, el("h2", {}, baslik), ust, kutu));
  async function yukle() {
    try { kutu.replaceChildren(...[].concat(await ciz(yukle))); }
    catch (e) { kutu.replaceChildren(el("p", { class: "hata-yazi" }, e.message)); }
  }
  await yukle();
  return yukle;
}

async function sBugun(kap) {
  await liste(kap, "Bugün giriş / çıkış (" + tarih(bugunISO(0)) + ")", async (yukle) => {
    const l = await Api.get("/api/konaklamalar/bugun");
    return [
      el("h3", {}, "Girişler"),
      tablo(["Rez.", "Misafir", "Oda", ""], l.filter((x) => x.islem === "giris").map((x) => [x.rezervasyonID, x.misafir, x.odaNo,
        dugme("Check-in", async () => { await Api.post("/api/konaklamalar/checkin", { rezervasyonID: x.rezervasyonID }); toast("Check-in tamamlandı."); await yukle(); })])),
      el("h3", {}, "Çıkışlar"),
      tablo(["Rez.", "Misafir", "Oda", ""], l.filter((x) => x.islem === "cikis").map((x) => {
        const tur = odemeTuru();
        return [x.rezervasyonID, x.misafir, x.odaNo, el("span", {}, tur, " ", dugme("Check-out", async () => {
          await Api.post("/api/konaklamalar/checkout", { rezervasyonID: x.rezervasyonID, odemeTuru: tur.value }); toast("Check-out tamamlandı."); await yukle();
        }))];
      })),
    ];
  });
}

async function sRezervasyonlar(kap) {
  const filtre = el("select", {}, ["tümü", "beklemede", "onayli", "tamamlandi", "iptal"].map((d) => el("option", { value: d }, d)));
  const yeni = el("p", {}, el("a", { href: "#/oda-ara" }, "+ Yeni rezervasyon (oda ara)"));
  const yenile = await liste(kap, "Rezervasyonlar (son 250)", async (yukle) => {
    const l = await Api.get("/api/rezervasyonlar");
    return tablo(["#", "Misafir", "Oda", "Giriş", "Çıkış", "Kişi", "Durum", ""],
      l.filter((r) => filtre.value === "tümü" || r.durum === filtre.value).map((r) => {
        const acik = (r.durum === "beklemede" || r.durum === "onayli") && !r.konaklamaID;
        const islemler = !acik ? "" : el("span", {},
          dugme("Check-in", async () => { await Api.post("/api/konaklamalar/checkin", { rezervasyonID: r.rezervasyonID }); toast("Check-in tamamlandı."); await yukle(); }), " ",
          dugme("İptal", async () => {
            if (!confirm("Rezervasyon #" + r.rezervasyonID + " iptal edilsin mi?")) return;
            await Api.put("/api/rezervasyonlar/" + r.rezervasyonID + "/iptal"); toast("İptal edildi."); await yukle();
          }, "tehlike"));
        return [r.rezervasyonID, r.misafirAdSoyad, r.odaNo, tarih(r.girisTarihi), tarih(r.cikisTarihi), r.kisiSayisi, rozet(r.durum), islemler];
      }));
  }, yeni, alan("Durum filtresi", filtre));
  filtre.addEventListener("change", yenile);
}

async function sKonaklamalar(kap) {
  const sadece = el("input", { type: "checkbox" });
  sadece.checked = true;
  const panel = el("div");

  async function yonet(k, yenile) {
    const kok = "/api/konaklamalar/" + k.konaklamaID;
    const [tutar, hizmetler, odemeler, ekHizmetler] = await Promise.all([
      Api.get(kok + "/tutar"), Api.get(kok + "/hizmetler"), Api.get(kok + "/odemeler"), Api.get("/api/ek-hizmetler")]);
    const odenen = odemeler.reduce((t, o) => t + o.tutar, 0);
    const icerik = [
      el("h2", {}, k.misafirAdSoyad + " - oda " + k.odaNo),
      el("div", { class: "ozet" },
        el("div", {}, "Toplam", el("strong", {}, para(tutar.toplamTutar))),
        el("div", {}, "Ödenen", el("strong", {}, para(odenen))),
        el("div", {}, "Kalan", el("strong", {}, para(Math.max(tutar.toplamTutar - odenen, 0))))),
      el("h3", {}, "Ek hizmetler"),
      tablo(["Hizmet", "Adet", "Birim fiyat", "Tarih"], hizmetler.map((h) => [h.hizmetAdi, h.adet, para(h.birimFiyat), tarih(h.tarih)])),
      el("h3", {}, "Ödemeler"),
      tablo(["Tarih", "Tür", "Tutar"], odemeler.map((o) => [tarihSaat(o.odemeTarihi), o.odemeTuru, para(o.tutar)])),
    ];
    if (!k.gercekCikis) {
      const hizmet = el("select", {}, ekHizmetler.map((h) => el("option", { value: h.ekHizmetID }, h.hizmetAdi + " (" + para(h.birimFiyat) + ")")));
      const adet = el("input", { type: "number", min: "1", max: "100", value: "1" });
      const miktar = el("input", { type: "number", min: "0.01", step: "0.01" });
      const odemeTur = odemeTuru();
      const cikisTur = odemeTuru();
      icerik.push(
        el("h3", {}, "İşlemler"),
        el("div", { class: "satir" }, alan("Ek hizmet", hizmet), alan("Adet", adet), dugme("Hizmet ekle", async () => {
          await Api.post(kok + "/hizmet", { ekHizmetID: Number(hizmet.value), adet: Number(adet.value) }); toast("Hizmet eklendi."); await yonet(k, yenile);
        })),
        el("div", { class: "satir" }, alan("Ödeme tutarı", miktar), alan("Tür", odemeTur), dugme("Ödeme al", async () => {
          await Api.post("/api/konaklamalar/odeme", { konaklamaID: k.konaklamaID, tutar: Number(miktar.value), odemeTuru: odemeTur.value }); toast("Ödeme kaydedildi."); await yonet(k, yenile);
        })),
        el("div", { class: "satir" }, alan("Kalan tutarın ödeme türü", cikisTur), dugme("Check-out", async () => {
          if (!confirm("Check-out yapılsın mı? Kalan tutar tahsil edilmiş sayılır.")) return;
          await Api.post("/api/konaklamalar/checkout", { rezervasyonID: k.rezervasyonID, odemeTuru: cikisTur.value });
          toast("Check-out tamamlandı."); panel.replaceChildren(); await yenile();
        }, "tehlike")));
    }
    panel.replaceChildren(el("section", { class: "kart" }, icerik));
  }

  const yenile = await liste(kap, "Konaklamalar", async (yukle) => {
    const l = await Api.get("/api/konaklamalar?sadeceAktif=" + sadece.checked);
    return tablo(["#", "Misafir", "Oda", "Giriş", "Çıkış", "Ödenen", ""], l.map((k) => [k.konaklamaID, k.misafirAdSoyad, k.odaNo,
      tarihSaat(k.gercekGiris), k.gercekCikis ? tarihSaat(k.gercekCikis) : "Devam ediyor", para(k.odenenTutar),
      dugme("Yönet", () => yonet(k, yukle))]));
  }, el("p", { class: "not" }, sadece, " Yalnızca devam edenler"));
  sadece.addEventListener("change", () => { panel.replaceChildren(); yenile(); });
  kap.append(panel);
}

async function sMisafirler(kap) {
  const tanim = [["ad", "Ad", "text"], ["soyad", "Soyad", "text"], ["kimlikNo", "TC Kimlik No", "text"],
    ["telefon", "Telefon", "tel"], ["eposta", "E-posta", "email"], ["dogumTarihi", "Doğum tarihi", "date"]];
  const g = {};
  for (const [ad, , tur] of tanim) g[ad] = el("input", { type: tur });
  const ara = el("input", { type: "search", placeholder: "Ad veya e-posta ara" });
  let yenile;
  kap.append(el("section", { class: "kart" }, el("h2", {}, "Gişe misafir kaydı"),
    el("div", { class: "satir" }, tanim.map(([ad, etiket]) => alan(etiket, g[ad])), dugme("Kaydet", async () => {
      const govde = {};
      for (const ad of Object.keys(g)) govde[ad] = g[ad].value.trim() || null;
      await Api.post("/api/misafirler/gise", govde);
      toast("Misafir kaydedildi.");
      Object.values(g).forEach((i) => { i.value = ""; });
      await yenile();
    }))));
  yenile = await liste(kap, "Misafirler", async () => {
    const l = await Api.get("/api/misafirler");
    const q = ara.value.trim().toLocaleLowerCase("tr");
    return tablo(["#", "Ad Soyad", "TC Kimlik", "Telefon", "E-posta"],
      l.filter((m) => !q || (m.ad + " " + m.soyad + " " + m.eposta).toLocaleLowerCase("tr").includes(q))
        .map((m) => [m.misafirID, m.ad + " " + m.soyad, m.kimlikNo, m.telefon, m.eposta]));
  }, ara);
  ara.addEventListener("change", () => yenile());
}

async function sTemizlik(kap) {
  await liste(kap, "Temizlik", async (yukle) => {
    const [odalar, personel, kayitlar] = await Promise.all([
      Api.get("/api/odalar/durum-ozeti"), Api.get("/api/personel"), Api.get("/api/temizlik")]);
    const gorevliler = personel.filter((p) => p.gorev === "kat_gorevlisi");
    return [
      el("h3", {}, "Temizlik bekleyen odalar"),
      tablo(["Oda", "Tip", "Kat görevlisi", ""], odalar.filter((o) => o.durum === "temizlikte").map((o) => {
        const sec = el("select", {}, gorevliler.map((p) => el("option", { value: p.personelID }, p.ad + " " + p.soyad)));
        return [o.odaNo, o.tipAdi, sec, dugme("Temizlendi", async () => {
          await Api.post("/api/temizlik", { odaID: o.odaID, personelID: Number(sec.value), durum: "tamamlandi" });
          toast("Oda " + o.odaNo + " boş durumuna alındı."); await yukle();
        })];
      })),
      el("h3", {}, "Son temizlik kayıtları"),
      tablo(["Tarih", "Oda", "Personel", "Durum"], kayitlar.slice(0, 30).map((k) => [tarihSaat(k.tarih), k.odaNo, k.personelAdSoyad, rozet(k.durum)])),
    ];
  });
}

async function sOdalar(kap) {
  await liste(kap, "Oda durumu", async (yukle) => {
    const l = await Api.get("/api/odalar/durum-ozeti");
    return tablo(["Oda", "Kat", "Tip", "Durum", "Son temizlik", ""], l.map((o) => {
      const yeni = o.durum === "bos" ? "bakimda" : o.durum === "bakimda" ? "bos" : null;
      return [o.odaNo, o.kat, o.tipAdi, rozet(o.durum), tarihSaat(o.sonTemizlik),
        !yeni ? "" : dugme(yeni === "bakimda" ? "Bakıma al" : "Bakımdan çıkar", async () => {
          await Api.put("/api/odalar/" + o.odaID + "/durum", { durum: yeni }); await yukle();
        }, "ikincil")];
    }));
  });
}
