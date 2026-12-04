using Labnote.Application.Abstractions;
using Labnote.Application.Common.Exceptions;
using Labnote.Application.Features.Authentication;
using Labnote.Application.Features.Authentication.Dtos;
using Labnote.Application.Features.Authentication.Validators;
using Moq;

namespace Labnote.Application.UnitTests.Features.Authentication;

// The service runs with its real validators, so validation is exercised the way callers observe it.
public class AuthServiceTests
{
    private const string Email = "ada@example.com";
    private const string Password = "correct horse battery";

    private static readonly UserAccount User = new(Guid.NewGuid(), Email);
    private static readonly AccessToken Token = new("signed.jwt.token", new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero));

    private readonly Mock<IIdentityManager> _identityManager = new();
    private readonly Mock<IJwtTokenGenerator> _tokenGenerator = new();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _tokenGenerator.Setup(generator => generator.Generate(User)).Returns(Token);

        _service = new AuthService(
            _identityManager.Object,
            _tokenGenerator.Object,
            new RegisterRequestValidator(),
            new LoginRequestValidator());
    }

    private static string EmailOfLength(int length) =>
        new string('a', length - "@example.com".Length) + "@example.com";

    private void GivenRegistrationResult(CreateUserResult result) =>
        _identityManager
            .Setup(manager => manager.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

    [Fact]
    public async Task RegisterAsync_ValidRequest_CreatesUserAndReturnsTokenForThem()
    {
        GivenRegistrationResult(CreateUserResult.Success(User));

        // The email is trimmed before it is stored; the password is kept exactly as typed.
        var response = await _service.RegisterAsync(new RegisterRequest($"  {Email} ", " padded password "));

        Assert.Equal(Token.Value, response.AccessToken);
        Assert.Equal(Token.ExpiresAt, response.ExpiresAt);
        Assert.Equal(new UserResponse(User.Id, Email), response.User);
        _identityManager.Verify(
            manager => manager.CreateUserAsync(Email, " padded password ", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_EmailAtMaxLength_IsAccepted()
    {
        GivenRegistrationResult(CreateUserResult.Success(User));
        var email = EmailOfLength(AuthConstraints.EmailMaxLength);

        await _service.RegisterAsync(new RegisterRequest(email, Password));

        _identityManager.Verify(
            manager => manager.CreateUserAsync(email, Password, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(AuthConstraints.PasswordMinLength)]
    [InlineData(AuthConstraints.PasswordMaxLength)]
    public async Task RegisterAsync_PasswordAtLengthLimit_IsAccepted(int passwordLength)
    {
        GivenRegistrationResult(CreateUserResult.Success(User));

        var response = await _service.RegisterAsync(new RegisterRequest(Email, new string('p', passwordLength)));

        Assert.Equal(Token.Value, response.AccessToken);
    }

    public static TheoryData<string?, string?, string> InvalidRegistrations => new()
    {
        { null, Password, nameof(RegisterRequest.Email) },
        { "   ", Password, nameof(RegisterRequest.Email) },
        { "not-an-email", Password, nameof(RegisterRequest.Email) },
        { EmailOfLength(AuthConstraints.EmailMaxLength + 1), Password, nameof(RegisterRequest.Email) },
        { Email, null, nameof(RegisterRequest.Password) },
        { Email, "", nameof(RegisterRequest.Password) },
        { Email, new string('p', AuthConstraints.PasswordMinLength - 1), nameof(RegisterRequest.Password) },
        { Email, new string('p', AuthConstraints.PasswordMaxLength + 1), nameof(RegisterRequest.Password) },
    };

    [Theory]
    [MemberData(nameof(InvalidRegistrations))]
    public async Task RegisterAsync_InvalidRequest_ThrowsValidationExceptionForFieldAndDoesNotCreateUser(
        string? email,
        string? password,
        string invalidField)
    {
        var exception = await Assert.ThrowsAsync<RequestValidationException>(
            () => _service.RegisterAsync(new RegisterRequest(email!, password!)));

        // Only the first failure per field is reported.
        var (field, messages) = Assert.Single(exception.Errors);
        Assert.Equal(invalidField, field);
        Assert.Single(messages);
        _identityManager.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RegisterAsync_EmailAlreadyRegistered_ThrowsDuplicateUserExceptionWithoutIssuingToken()
    {
        GivenRegistrationResult(CreateUserResult.DuplicateEmail());

        await Assert.ThrowsAsync<DuplicateUserException>(
            () => _service.RegisterAsync(new RegisterRequest(Email, Password)));

        _tokenGenerator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RegisterAsync_RejectedByIdentityStore_ThrowsValidationExceptionWithStoreErrors()
    {
        var storeErrors = new Dictionary<string, string[]>
        {
            [nameof(RegisterRequest.Password)] = ["Passwords must use at least 1 different characters."],
        };
        GivenRegistrationResult(CreateUserResult.Rejected(storeErrors));

        var exception = await Assert.ThrowsAsync<RequestValidationException>(
            () => _service.RegisterAsync(new RegisterRequest(Email, Password)));

        Assert.Equal(storeErrors, exception.Errors);
        _tokenGenerator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task LoginAsync_ValidCredentials_ReturnsTokenForUser()
    {
        _identityManager
            .Setup(manager => manager.ValidateCredentialsAsync(Email, Password, It.IsAny<CancellationToken>()))
            .ReturnsAsync(User);

        var response = await _service.LoginAsync(new LoginRequest($" {Email} ", Password));

        Assert.Equal(Token.Value, response.AccessToken);
        Assert.Equal(Token.ExpiresAt, response.ExpiresAt);
        Assert.Equal(new UserResponse(User.Id, Email), response.User);
    }

    [Theory]
    [InlineData(Email, "wrong password")]
    // Login only checks presence: a malformed email is a failed login, not a validation error.
    [InlineData("not-an-email", Password)]
    public async Task LoginAsync_CredentialsDoNotMatch_ThrowsInvalidCredentialsExceptionWithoutIssuingToken(
        string email,
        string password)
    {
        _identityManager
            .Setup(manager => manager.ValidateCredentialsAsync(email, password, It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserAccount?)null);

        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => _service.LoginAsync(new LoginRequest(email, password)));

        _tokenGenerator.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null, Password, nameof(LoginRequest.Email))]
    [InlineData("", Password, nameof(LoginRequest.Email))]
    [InlineData("   ", Password, nameof(LoginRequest.Email))]
    [InlineData(Email, null, nameof(LoginRequest.Password))]
    [InlineData(Email, "", nameof(LoginRequest.Password))]
    public async Task LoginAsync_MissingEmailOrPassword_ThrowsValidationExceptionWithoutCheckingCredentials(
        string? email,
        string? password,
        string invalidField)
    {
        var exception = await Assert.ThrowsAsync<RequestValidationException>(
            () => _service.LoginAsync(new LoginRequest(email!, password!)));

        Assert.Equal([invalidField], exception.Errors.Keys);
        _identityManager.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetCurrentUserAsync_ExistingUser_ReturnsUser()
    {
        _identityManager
            .Setup(manager => manager.FindByIdAsync(User.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(User);

        var response = await _service.GetCurrentUserAsync(User.Id);

        Assert.Equal(new UserResponse(User.Id, Email), response);
    }

    [Fact]
    public async Task GetCurrentUserAsync_UnknownUser_ThrowsNotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetCurrentUserAsync(Guid.NewGuid()));
    }
}
