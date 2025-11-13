using Microsoft.AspNetCore.DataProtection;

namespace ResettlementSolution.Services
{
    public class DataProtectorEncryptionService : IEncryptionService
    {
        private readonly IDataProtector _protector;
        public DataProtectorEncryptionService(IDataProtectionProvider provider)
        {
            _protector = provider.CreateProtector("ResettlementSolution.NationalId");
        }

        public string Protect(string plain) => _protector.Protect(plain);
        public string Unprotect(string protectedValue) => _protector.Unprotect(protectedValue);
    }
}