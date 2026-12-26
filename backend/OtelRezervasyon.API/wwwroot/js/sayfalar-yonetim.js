const AYLAR = ["Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"];

// Kütüphane kullanmadan basit sütun grafik.
function grafik(veri, anahtar, bicim) {
  const enBuyuk = Math.max(1, ...veri.map((v) => v[anahtar]));
  return el("div", { class: "grafik" }, veri.map((v) =>
    el("div", { class: "sutun", title: AYLAR[v.ay - 1] + ": " + bicim(v[anahtar]) },
      el("span", {}, v[anahtar] ? bicim(v[anahtar]) : ""),
      el("div", { style: "height:" + (v[anahtar] / enBuyuk) * 75 + "%" }),
      el("span", {}, AYLAR[v.ay - 1].slice(0, 3)))));
}

async function sRaporlar(kap) {
  const simdi = new Date();
  const yil = el("input", { type: "number", min: "2000", max: "2100", value: String(simdi.getFullYear()) });
  const ay = el("select", {}, AYLAR.map((a, i) => el("option", { value: String(i + 1) }, a)));
  ay.value = String(simdi.getMonth() + 1);
  let yenile;
  const secim = el("div", { class: "satir" }, alan("Yıl", yil), alan("Ay", ay), dugme("Göster", () => yenile()));

  yenile = await liste(kap, "Doluluk ve gelir", async () => {
    const [r, yillik] = await Promise.all([
      Api.get("/api/raporlar/aylik?yil=" + yil.value + "&ay=" + ay.value),
      Api.get("/api/raporlar/yillik-grafik?yil=" + yil.value)]);
    return [
      el("div", { class: "ozet" },
        el("div", {}, "Doluluk oranı", el("strong", {}, "%" + r.dolulukOrani)),
        el("div", {}, "Dolu gece / kapasite", el("strong", {}, r.doluGece + " / " + r.kapasiteGece)),
        el("div", {}, "Aylık gelir", el("strong", {}, para(r.gelir)))),
      el("h3", {}, yil.value + " aylık gelir (bin ₺)"),
      grafik(yillik, "gelir", (d) => (d / 1000).toLocaleString("tr-TR", { maximumFractionDigits: 1 })),
      el("h3", {}, yil.value + " aylık doluluk (%)"),
      grafik(yillik, "dolulukOrani", (d) => Math.round(d)),
    ];
  }, secim);

  await liste(kap, "İşlem günlüğü (son 100)", async () => {
    const l = await Api.get("/api/raporlar/loglar?limit=100");
    return tablo(["Zaman", "Tablo", "İşlem", "Kayıt", "Eski değer", "Yeni değer"],
      l.map((x) => [tarihSaat(x.islemZamani), x.tabloAdi, x.islemTuru, x.kayitID, x.eskiDeger, x.yeniDeger]));
  });

  await liste(kap, "E-posta bildirimleri", async () => {
    const l = await Api.get("/api/raporlar/bildirimler");
    return tablo(["Zaman", "Alıcı", "Konu", "Durum"], l.map((b) => [tarihSaat(b.gonderimZamani), b.aliciEposta, b.konu, b.durum]));
  }, el("p", { class: "not" }, "Uygulama yeniden başlatılınca bu liste sıfırlanır."));
}

async function sPersonel(kap) {
  const ad = el("input"), soyad = el("input"), kAdi = el("input", { autocomplete: "off" });
  const sifre = el("input", { type: "password", autocomplete: "new-password" });
  const giris = el("input", { type: "date", value: bugunISO(0) });
  const gorev = el("select", {}, ["resepsiyon", "kat_gorevlisi", "yonetici"].map((g) => el("option", { value: g }, g)));
  let yenile;
  kap.append(el("section", { class: "kart" }, el("h2", {}, "Yeni personel"),
    el("div", { class: "satir" }, alan("Ad", ad), alan("Soyad", soyad), alan("Görev", gorev), alan("İşe giriş", giris),
      alan("Kullanıcı adı", kAdi), alan("Şifre", sifre), dugme("Ekle", async () => {
        await Api.post("/api/personel", { ad: ad.value.trim(), soyad: soyad.value.trim(), gorev: gorev.value,
          iseGirisTarihi: giris.value, kullaniciAdi: kAdi.value.trim() || null, sifre: sifre.value || null });
        toast("Personel eklendi.");
        for (const g of [ad, soyad, kAdi, sifre]) g.value = "";
        await yenile();
      })),
    el("p", { class: "not" }, "Giriş hesabı yalnızca resepsiyon ve yönetici için, kullanıcı adı ve şifre birlikte girilirse açılır.")));

  yenile = await liste(kap, "Personel", async (yukle) => {
    const l = await Api.get("/api/personel");
    return tablo(["#", "Ad Soyad", "Görev", "İşe giriş", ""], l.map((p) => [p.personelID, p.ad + " " + p.soyad, p.gorev, tarih(p.iseGirisTarihi),
      p.personelID === Oturum.personelID ? "(siz)" : dugme("Sil", async () => {
        if (!confirm(p.ad + " " + p.soyad + " silinsin mi?")) return;
        await Api.del("/api/personel/" + p.personelID); toast("Personel silindi."); await yukle();
      }, "tehlike")]));
  });
}

async function sFiyatlar(kap) {
  const tip = el("select");
  try {
    for (const t of await Api.get("/api/oda-tipleri")) tip.append(el("option", { value: t.odaTipiID }, t.tipAdi));
  } catch (e) { toast(e.message, true); }
  const bas = el("input", { type: "date" }), bit = el("input", { type: "date" });
  const fiyat = el("input", { type: "number", min: "1", step: "0.01" });
  let yenile;
  kap.append(el("section", { class: "kart" }, el("h2", {}, "Yeni sezon fiyatı"),
    el("div", { class: "satir" }, alan("Oda tipi", tip), alan("Başlangıç", bas), alan("Bitiş", bit), alan("Gecelik fiyat", fiyat),
      dugme("Ekle", async () => {
        if (!bas.value || !bit.value) throw new Error("Tarih aralığını seçin.");
        await Api.post("/api/sezon-fiyatlari", { odaTipiID: Number(tip.value), baslangicTarihi: bas.value, bitisTarihi: bit.value, gecelikFiyat: Number(fiyat.value) });
        toast("Sezon fiyatı eklendi."); await yenile();
      }))));

  yenile = await liste(kap, "Sezon fiyatları", async (yukle) => {
    const l = await Api.get("/api/sezon-fiyatlari");
    return tablo(["Tip", "Başlangıç", "Bitiş", "Gecelik", ""], l.map((s) => [s.tipAdi, tarih(s.baslangicTarihi), tarih(s.bitisTarihi), para(s.gecelikFiyat),
      dugme("Sil", async () => {
        if (!confirm("Bu sezon fiyatı silinsin mi?")) return;
        await Api.del("/api/sezon-fiyatlari/" + s.sezonFiyatiID); toast("Silindi."); await yukle();
      }, "tehlike")]));
  });
}
