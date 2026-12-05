using Labnote.Auth.Application.Abstractions;
using Labnote.Auth.Application.Exceptions;
using Labnote.Auth.Domain;
using Labnote.SharedKernel.Exceptions;
using Labnote.Auth.Application.Features.Authentication;
using Labnote.Auth.Application.Features.Authentication.Dtos;
using Labnote.Auth.Application.Features.Authentication.Validators;
using Moq;

namespace Labnote.Auth.Application.UnitTests.Features.Authentication;

// The service runs with its real validators, so validation is exercised the way callers observe it.
public class AuthServiceTests
{
    private const string Email = "ada@example.com";

    // Meets every PasswordPolicy requirement: length, uppercase, lowercase, digit and special character.
    private const string Password = "Correct-Horse-7";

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

    /// <summary>
    /// A well-formed email of exactly <paramref name="length"/> characters: a 64-character name, two
    /// 63-character domain labels, a last label sized to fit, and ".com".
    /// </summary>
    private static string EmailOfLength(int length)
    {
        var name = new string('a', 64);
        var label = new string('b', 63);
        var lastLabel = new string('c', length - $"{name}@{label}.{label}..com".Length);

        return $"{name}@{label}.{label}.{lastLabel}.com";
    }

    /// <summary>
    /// A password of exactly <paramref name="length"/> characters that meets every character requirement.
    /// </summary>
    private static string PasswordOfLength(int length) => "Aa1!".PadRight(length, 'p');

    private static string MessageOf(string requirementCode) =>
        PasswordPolicy.Requirements.Single(requirement => requirement.Code == requirementCode).Message;

    private void GivenRegistrationResult(CreateUserResult result) =>
        _identityManager
            .Setup(manager => manager.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

    [Fact]
    public async Task RegisterAsync_ValidRequest_CreatesUserAndReturnsTokenForThem()
    {
        GivenRegistrationResult(CreateUserResult.Success(User));

        // The email is trimmed before it is stored; the password is kept exactly as typed.
        var response = await _service.RegisterAsync(new RegisterRequest($"  {Email} ", " Padded-Passw0rd "));

        Assert.Equal(Token.Value, response.AccessToken);
        Assert.Equal(Token.ExpiresAt, response.ExpiresAt);
        Assert.Equal(new UserResponse(User.Id, Email), response.User);
        _identityManager.Verify(
            manager => manager.CreateUserAsync(Email, " Padded-Passw0rd ", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData("ada.lovelace+labnote@mail.example.co.uk")]
    [InlineData("o'brien_99@sub-domain.example.org")]
    public async Task RegisterAsync_WellFormedEmail_IsAccepted(string email)
    {
        GivenRegistrationResult(CreateUserResult.Success(User));

        await _service.RegisterAsync(new RegisterRequest(email, Password));

        _identityManager.Verify(
            manager => manager.CreateUserAsync(email, Password, It.IsAny<CancellationToken>()),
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

    public static TheoryData<string?, string> InvalidEmails => new()
    {
        { null, RegisterRequestValidator.EmailRequiredMessage },
        { "   ", RegisterRequestValidator.EmailRequiredMessage },
        { EmailOfLength(AuthConstraints.EmailMaxLength + 1), RegisterRequestValidator.EmailTooLongMessage },
        { "not-an-email", RegisterRequestValidator.EmailInvalidMessage },
        { "ada@@example.com", RegisterRequestValidator.EmailInvalidMessage },
        { "ada lovelace@example.com", RegisterRequestValidator.EmailInvalidMessage },
        { "ada..lovelace@example.com", RegisterRequestValidator.EmailInvalidMessage },
        { $"{new string('a', 65)}@example.com", RegisterRequestValidator.EmailInvalidMessage },
        { "ada@example", RegisterRequestValidator.EmailInvalidMessage },
        { "ada@example.c", RegisterRequestValidator.EmailInvalidMessage },
        { "ada@-example.com", RegisterRequestValidator.EmailInvalidMessage },
    };

    [Theory]
    [MemberData(nameof(InvalidEmails))]
    public async Task RegisterAsync_InvalidEmail_ThrowsValidationExceptionWithItsFirstFailureOnly(
        string? email,
        string expectedMessage)
    {
        var exception = await Assert.ThrowsAsync<RequestValidationException>(
            () => _service.RegisterAsync(new RegisterRequest(email!, Password)));

        var (field, messages) = Assert.Single(exception.Errors);
        Assert.Equal(nameof(RegisterRequest.Email), field);
        Assert.Equal([expectedMessage], messages);
        _identityManager.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(AuthConstraints.PasswordMinLength)]
    [InlineData(AuthConstraints.PasswordMaxLength)]
    public async Task RegisterAsync_PasswordAtLengthLimit_IsAccepted(int passwordLength)
    {
        GivenRegistrationResult(CreateUserResult.Success(User));

        var response = await _service.RegisterAsync(new RegisterRequest(Email, PasswordOfLength(passwordLength)));

        Assert.Equal(Token.Value, response.AccessToken);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task RegisterAsync_MissingPassword_ThrowsValidationExceptionSayingOnlyThatItIsRequired(string? password)
    {
        var exception = await Assert.ThrowsAsync<RequestValidationException>(
            () => _service.RegisterAsync(new RegisterRequest(Email, password!)));

        var (field, messages) = Assert.Single(exception.Errors);
        Assert.Equal(nameof(RegisterRequest.Password), field);
        Assert.Equal([RegisterRequestValidator.PasswordRequiredMessage], messages);
        _identityManager.VerifyNoOtherCalls();
    }

    public static TheoryData<string, string> PasswordsMissingOneRequirement => new()
    {
        { PasswordOfLength(AuthConstraints.PasswordMinLength - 1), "PasswordTooShort" },
        { PasswordOfLength(AuthConstraints.PasswordMaxLength + 1), "PasswordTooLong" },
        { "correct-horse-7", "PasswordRequiresUpper" },
        { "CORRECT-HORSE-7", "PasswordRequiresLower" },
        { "Correct-Horse-x", "PasswordRequiresDigit" },
        { "CorrectHorse77", "PasswordRequiresPunctuation" },

        // Neither a space nor a non-ASCII symbol counts as the special character.
        { "Correct Horse 7", "PasswordRequiresPunctuation" },
        { "CorrectHorse7€", "PasswordRequiresPunctuation" },
    };

    [Theory]
    [MemberData(nameof(PasswordsMissingOneRequirement))]
    public async Task RegisterAsync_PasswordMissingOneRequirement_ThrowsValidationExceptionNamingThatRequirement(
        string password,
        string requirementCode)
    {
        var exception = await Assert.ThrowsAsync<RequestValidationException>(
            () => _service.RegisterAsync(new RegisterRequest(Email, password)));

        var (field, messages) = Assert.Single(exception.Errors);
        Assert.Equal(nameof(RegisterRequest.Password), field);
        Assert.Equal([MessageOf(requirementCode)], messages);
        _identityManager.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RegisterAsync_WhitespaceOnlyPassword_IsNotMissingButToldEveryRequirementItLacks()
    {
        // Whitespace is a legitimate password character: eight spaces are long enough, yet lack all four character kinds.
        var password = new string(' ', AuthConstraints.PasswordMinLength);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(
            () => _service.RegisterAsync(new RegisterRequest(Email, password)));

        string[] expected =
        [
            MessageOf("PasswordRequiresUpper"),
            MessageOf("PasswordRequiresLower"),
            MessageOf("PasswordRequiresDigit"),
            MessageOf("PasswordRequiresPunctuation"),
        ];
        var (field, messages) = Assert.Single(exception.Errors);
        Assert.Equal(nameof(RegisterRequest.Password), field);
        Assert.Equal(expected, messages);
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
            [nameof(RegisterRequest.Email)] = ["Email 'ada@example.com' is invalid."],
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
