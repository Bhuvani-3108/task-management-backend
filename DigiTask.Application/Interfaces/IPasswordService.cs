namespace DigiTask.Application.Interfaces
{
    public interface IPasswordService
    {
        string Hash(string plainPassword);

        bool Verify(string hashedPassword, string plainPassword);
    }
}