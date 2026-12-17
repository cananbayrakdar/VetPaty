using VetPaty.Common;
using VetPaty.Dtos.Pets;
using VetPaty.Models.Entities;

namespace VetPaty.Services;

// Üyenin evcil hayvanları (F7). Her metot ownerId alır (D19): sahiplik kontrolü burada yapılır (D18),
// başkasının hayvanı "yok" gibi davranılır → controller 404 döner (D17, S8).
public interface IPetService
{
    Task<List<Pet>> GetMyPetsAsync(string ownerId);
    Task<List<Pet>> FindMyPetsByNameAsync(string name, string ownerId);
    Task<Pet?> GetMyPetAsync(int id, string ownerId);
    Task<ServiceResult<int>> CreateAsync(PetInput input, string ownerId);
    Task<ServiceResult> UpdateAsync(int id, PetInput input, string ownerId);
    Task<ServiceResult<DeleteOutcome>> DeleteAsync(int id, string ownerId);

    Task<List<PetBreed>> GetBreedsAsync();
}
