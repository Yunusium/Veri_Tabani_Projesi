using OtelRezervasyon.API.DTOs;
using OtelRezervasyon.API.Entities;
using OtelRezervasyon.API.Repositories;

namespace OtelRezervasyon.API.Services;

public class OtelYonetimService
{
    private readonly OtelYonetimRepository _repo;

    public OtelYonetimService(OtelYonetimRepository repo) => _repo = repo;

    public Task<List<OdaTipi>> GetOdaTipleriAsync() => _repo.GetOdaTipleriAsync();
    public Task<int> CreateOdaTipiAsync(OdaTipiRequest req) => _repo.CreateOdaTipiAsync(req);
    public Task<bool> UpdateOdaTipiAsync(int id, OdaTipiRequest req) => _repo.UpdateOdaTipiAsync(id, req);
    public Task<bool> DeleteOdaTipiAsync(int id) => _repo.DeleteOdaTipiAsync(id);

    public Task<List<Oda>> GetOdalarAsync() => _repo.GetOdalarAsync();
    public Task<List<OdaDurumuView>> GetOdaDurumuViewAsync() => _repo.GetOdaDurumuViewAsync();
    public Task<int> CreateOdaAsync(OdaRequest req) => _repo.CreateOdaAsync(req);
    public Task<bool> UpdateOdaAsync(int id, OdaRequest req) => _repo.UpdateOdaAsync(id, req);
    public Task<bool> UpdateOdaDurumAsync(int id, string durum) => _repo.UpdateOdaDurumAsync(id, durum);
    public Task<bool> DeleteOdaAsync(int id) => _repo.DeleteOdaAsync(id);

    public Task<List<SezonFiyati>> GetSezonFiyatlariAsync() => _repo.GetSezonFiyatlariAsync();
    public Task<int> CreateSezonFiyatiAsync(SezonFiyatiRequest req) => _repo.CreateSezonFiyatiAsync(req);
    public Task<bool> UpdateSezonFiyatiAsync(int id, SezonFiyatiRequest req) => _repo.UpdateSezonFiyatiAsync(id, req);
    public Task<bool> DeleteSezonFiyatiAsync(int id) => _repo.DeleteSezonFiyatiAsync(id);

    public Task<List<EkHizmet>> GetEkHizmetlerAsync() => _repo.GetEkHizmetlerAsync();
    public Task<int> CreateEkHizmetAsync(EkHizmetRequest req) => _repo.CreateEkHizmetAsync(req);
    public Task<bool> UpdateEkHizmetAsync(int id, EkHizmetRequest req) => _repo.UpdateEkHizmetAsync(id, req);
    public Task<bool> DeleteEkHizmetAsync(int id) => _repo.DeleteEkHizmetAsync(id);

    public Task<List<Personel>> GetPersonellerAsync() => _repo.GetPersonellerAsync();
    public Task<int> CreatePersonelAsync(PersonelRequest req)
    {
        var hash = string.IsNullOrWhiteSpace(req.Sifre) ? null : BCrypt.Net.BCrypt.HashPassword(req.Sifre);
        return _repo.CreatePersonelAsync(req, hash);
    }
    public Task<bool> UpdatePersonelAsync(int id, PersonelRequest req) => _repo.UpdatePersonelAsync(id, req);
    public Task<bool> DeletePersonelAsync(int id) => _repo.DeletePersonelAsync(id);

    public Task<List<Misafir>> GetMisafirlerAsync() => _repo.GetMisafirlerAsync();
    public Task<Misafir?> GetMisafirByIdAsync(int id) => _repo.GetMisafirByIdAsync(id);
    public Task<bool> UpdateMisafirAsync(int id, MisafirUpdateRequest req) => _repo.UpdateMisafirAsync(id, req);

    public Task<List<TemizlikKaydi>> GetTemizlikKayitlariAsync() => _repo.GetTemizlikKayitlariAsync();
    public Task<int> CreateTemizlikKaydiAsync(TemizlikCreateRequest req) => _repo.CreateTemizlikKaydiAsync(req);
    public Task<bool> CompleteTemizlikAsync(int id) => _repo.CompleteTemizlikAsync(id);
}
