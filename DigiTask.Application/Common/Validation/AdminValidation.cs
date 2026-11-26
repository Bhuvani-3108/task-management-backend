using System.Net.Mail;

namespace DigiTask.Application.Common.Validation
{
    public static class AdminValidation
    {
        public static (string Name, string Email) Validate(
            string name,
            string email)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Name is required.");

            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Email is required.");

            var validatedName = name.Trim();
            var validatedEmail = email.Trim().ToLowerInvariant();

            if (validatedName.Length > 200)
                throw new ArgumentException("Name must be at most 200 characters.");

            try
            {
                _ = new MailAddress(validatedEmail);
            }
            catch (FormatException)
            {
                throw new ArgumentException("Invalid email address.");
            }

            return (validatedName, validatedEmail);
        }

        public static void ValidatePassword(
            string password,
            string confirmPassword)
        {
            EmployeeValidation.ValidatePassword(password, confirmPassword);
        }
    }
}
