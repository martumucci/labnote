using Labnote.Application.Features.Authentication;
using Labnote.Application.Features.Authentication.Dtos;
using Labnote.Infrastructure.Authentication;
using Labnote.Infrastructure.UnitTests.Support;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using Npgsql;

namespace Labnote.Infrastructure.UnitTests.Authentication;

public class IdentityManagerTests
{
    private const string Email = "ada@example.com";
    private const string Password = "correct horse battery";

    private readonly Mock<UserManager<ApplicationUser>> _userManager;
    private readonly IdentityManager _identityManager;

    public IdentityManagerTests()
    {
        // UserManager has no interface; its members are virtual, so it is mocked with only a store behind it.
        _userManager = new Mock<UserManager<ApplicationUser>>(
            Mock.Of<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);

        _userManager
            .Setup(manager => manager.NormalizeEmail(It.IsAny<string?>()))
            .Returns((string? email) => email?.ToUpperInvariant());

        _identityManager = new IdentityManager(_userManager.Object);
    }

    private static ApplicationUser StoredUser(string email = Email) =>
        new() { Id = Guid.NewGuid(), UserName = email, Email = email, NormalizedEmail = email.ToUpperInvariant() };

    private void GivenStoredUsers(params ApplicationUser[] users) =>
        _userManager.Setup(manager => manager.Users).Returns(new AsyncQueryable<ApplicationUser>(users));

    private void GivenCreateResult(IdentityResult result) =>
        _userManager
            .Setup(manager => manager.CreateAsync(It.IsAny<ApplicationUser>(), Password))
            .ReturnsAsync(result);

    private void GivenCreateFailure(Exception exception) =>
        _userManager
            .Setup(manager => manager.CreateAsync(It.IsAny<ApplicationUser>(), Password))
            .ThrowsAsync(exception);

    private static DbUpdateException DatabaseFailure(string sqlState) =>
        new("Saving failed.", new PostgresException("Constraint violated.", "ERROR", "ERROR", sqlState));

    [Fact]
    public async Task CreateUserAsync_StoreAcceptsUser_ReturnsAccountOfUserCreatedWithEmailAsUserName()
    {
        ApplicationUser? created = null;
        _userManager
            .Setup(manager => manager.CreateAsync(It.IsAny<ApplicationUser>(), Password))
            .Callback((ApplicationUser user, string _) => created = user)
            .ReturnsAsync(IdentityResult.Success);

        var result = await _identityManager.CreateUserAsync(Email, Password);

        Assert.True(result.Succeeded);
        Assert.False(result.IsDuplicateEmail);
        Assert.NotNull(created);
        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal(Email, created.Email);
        Assert.Equal(Email, created.UserName);
        Assert.Equal(created.Id, result.User.Id);
        Assert.Equal(Email, result.User.Email);
    }

    [Theory]
    [InlineData(nameof(IdentityErrorDescriber.DuplicateEmail))]
    [InlineData(nameof(IdentityErrorDescriber.DuplicateUserName))]
    public async Task CreateUserAsync_StoreReportsDuplicate_ReturnsDuplicateEmail(string errorCode)
    {
        GivenCreateResult(IdentityResult.Failed(new IdentityError { Code = errorCode, Description = "Already taken." }));

        var result = await _identityManager.CreateUserAsync(Email, Password);

        Assert.True(result.IsDuplicateEmail);
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task CreateUserAsync_UniqueIndexRejectsConcurrentRegistration_ReturnsDuplicateEmail()
    {
        GivenCreateFailure(DatabaseFailure(PostgresErrorCodes.UniqueViolation));

        var result = await _identityManager.CreateUserAsync(Email, Password);

        Assert.True(result.IsDuplicateEmail);
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task CreateUserAsync_OtherDatabaseFailure_IsNotReportedAsDuplicate()
    {
        var failure = DatabaseFailure(PostgresErrorCodes.NotNullViolation);
        GivenCreateFailure(failure);

        var thrown = await Assert.ThrowsAsync<DbUpdateException>(
            () => _identityManager.CreateUserAsync(Email, Password));

        Assert.Same(failure, thrown);
    }

    [Fact]
    public async Task CreateUserAsync_StoreRejectsUser_ReturnsMessagesGroupedByRequestField()
    {
        // Password errors carry the codes of the PasswordPolicy requirements; any other error is about the email.
        var passwordErrors = PasswordPolicy.Requirements
            .Select(requirement => new IdentityError { Code = requirement.Code, Description = requirement.Message });
        GivenCreateResult(IdentityResult.Failed(
        [
            .. passwordErrors,
            new IdentityError { Code = nameof(IdentityErrorDescriber.InvalidEmail), Description = "Not an email." },
        ]));

        var result = await _identityManager.CreateUserAsync(Email, Password);

        Assert.False(result.Succeeded);
        Assert.False(result.IsDuplicateEmail);
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal(
            PasswordPolicy.Requirements.Select(requirement => requirement.Message),
            result.Errors[nameof(RegisterRequest.Password)]);
        Assert.Equal(["Not an email."], result.Errors[nameof(RegisterRequest.Email)]);
    }

    [Fact]
    public async Task CreateUserAsync_AlreadyCancelled_ThrowsWithoutCreatingUser()
    {
        var cancelled = new CancellationToken(canceled: true);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _identityManager.CreateUserAsync(Email, Password, cancelled));

        _userManager.Verify(
            manager => manager.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task ValidateCredentialsAsync_EmailInAnotherCasingAndCorrectPassword_ReturnsAccount()
    {
        var user = StoredUser();
        GivenStoredUsers(StoredUser("grace@example.com"), user);
        _userManager.Setup(manager => manager.CheckPasswordAsync(user, Password)).ReturnsAsync(true);

        var account = await _identityManager.ValidateCredentialsAsync("Ada@Example.COM", Password);

        Assert.NotNull(account);
        Assert.Equal(user.Id, account.Id);
        Assert.Equal(Email, account.Email);
    }

    [Fact]
    public async Task ValidateCredentialsAsync_WrongPassword_ReturnsNull()
    {
        var user = StoredUser();
        GivenStoredUsers(user);
        _userManager.Setup(manager => manager.CheckPasswordAsync(user, Password)).ReturnsAsync(true);

        var account = await _identityManager.ValidateCredentialsAsync(Email, "wrong password");

        Assert.Null(account);
    }

    [Fact]
    public async Task ValidateCredentialsAsync_UnknownEmail_ReturnsNullWithoutCheckingPassword()
    {
        GivenStoredUsers(StoredUser("grace@example.com"));

        var account = await _identityManager.ValidateCredentialsAsync(Email, Password);

        Assert.Null(account);
        _userManager.Verify(
            manager => manager.CheckPasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task FindByIdAsync_ExistingUser_ReturnsAccount()
    {
        var user = StoredUser();
        GivenStoredUsers(StoredUser("grace@example.com"), user);

        var account = await _identityManager.FindByIdAsync(user.Id);

        Assert.NotNull(account);
        Assert.Equal(user.Id, account.Id);
        Assert.Equal(Email, account.Email);
    }

    [Fact]
    public async Task FindByIdAsync_UnknownUser_ReturnsNull()
    {
        GivenStoredUsers(StoredUser());

        var account = await _identityManager.FindByIdAsync(Guid.NewGuid());

        Assert.Null(account);
    }
}
