// Token yalnızca bellekte tutulur (localStorage/sessionStorage kullanılmaz); sayfa yenilenince oturum kapanır.
const Api = (() => {
  let token = null;
  const api = { onYetkisiz: () => {} };

  async function istek(yol, method, govde) {
    const basliklar = { Accept: "application/json" };
    if (govde !== undefined) basliklar["Content-Type"] = "application/json";
    if (token) basliklar["Authorization"] = "Bearer " + token;

    let cevap;
    try {
      cevap = await fetch(yol, { method, headers: basliklar, body: govde !== undefined ? JSON.stringify(govde) : undefined });
    } catch {
      throw new Error("Sunucuya ulaşılamadı.");
    }

    const metin = await cevap.text();
    let veri = null;
    if (metin) { try { veri = JSON.parse(metin); } catch { veri = metin; } }

    if (!cevap.ok) {
      if (cevap.status === 401 && token) { api.onYetkisiz(); throw new Error("Oturum süresi doldu, yeniden giriş yapın."); }
      if (cevap.status === 403) throw new Error("Bu işlem için yetkiniz yok.");
      let mesaj = (veri && veri.hata) || "İstek başarısız (HTTP " + cevap.status + ").";
      if (veri && veri.detaylar) {
        const d = Object.values(veri.detaylar).flat();
        if (d.length) mesaj += " " + d.join(" ");
      }
      throw new Error(mesaj);
    }
    return veri;
  }

  api.setToken = (t) => { token = t; };
  api.get = (yol) => istek(yol, "GET");
  api.post = (yol, govde) => istek(yol, "POST", govde === undefined ? {} : govde);
  api.put = (yol, govde) => istek(yol, "PUT", govde);
  api.del = (yol) => istek(yol, "DELETE");
  return api;
})();
