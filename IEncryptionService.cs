namespace ResettlementSolution.Services
{
    public interface IEncryptionService
    {
        string Protect(string plain);
        string Unprotect(string protectedValue);
    }
}