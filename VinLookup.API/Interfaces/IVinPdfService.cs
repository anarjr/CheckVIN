using VinLookup.API.DTOs;

namespace VinLookup.API.Interfaces;

public interface IVinPdfService
{
    byte[] Generate(VinResultDto result);
}
