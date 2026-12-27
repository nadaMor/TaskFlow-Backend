using Microsoft.AspNetCore.Identity;
using TaskFlow.Core.Entities;

namespace TaskFlow.Tests.UnitTest;

public class PasswordTests
{
    private readonly PasswordHasher<User> _passwordHasher = new();

    [Fact]
    public void HashPasswordDoesNotStorePlaintextAndVerifiesCorrectPassword()
    {
        var user = new User { Email = "user@example.test" };
        const string password = "correct-horse-battery-staple";

        var hash = _passwordHasher.HashPassword(user, password);

        Assert.NotEqual(password, hash);
        Assert.Equal(
            PasswordVerificationResult.Success,
            _passwordHasher.VerifyHashedPassword(user, hash, password));
    }

    [Fact]
    public void VerifyHashedPasswordRejectsIncorrectPassword()
    {
        var user = new User { Email = "user@example.test" };
        var hash = _passwordHasher.HashPassword(user, "correct-password");

        var result = _passwordHasher.VerifyHashedPassword(
            user, hash, "incorrect-password");

        Assert.Equal(PasswordVerificationResult.Failed, result);
    }
}