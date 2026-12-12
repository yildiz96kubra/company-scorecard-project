using ScoreCard.Organizations.Domain;
using static ScoreCard.Organizations.Domain.SignUpRequestValidator;

namespace ScoreCard.Organizations.Tests;

public class SignUpRequestValidatorTests
{
    private static SignUpInput Valid() => new("Demir Mühendislik", "Ayşe Demir", "ayse@demir.com.tr", new string('p', 12), "TRY");

    [Fact]
    public void AC2_valid_input_has_no_errors() => Assert.Empty(Validate(Valid()));

    [Theory]
    [InlineData(null, Codes.Required)]
    [InlineData("", Codes.Required)]
    [InlineData("   ", Codes.Required)]
    public void AC2_blank_names_are_required(string? value, string code)
    {
        var errors = Validate(Valid() with { OrganizationName = value, FullName = value });

        Assert.Equal([code], errors["organizationName"]);
        Assert.Equal([code], errors["fullName"]);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void AC2_name_length_boundaries_after_trim(int length, bool valid)
    {
        var name = "  " + new string('a', length) + "  ";
        var errors = Validate(Valid() with { OrganizationName = name, FullName = name });

        Assert.Equal(valid, !errors.ContainsKey("organizationName"));
        Assert.Equal(valid, !errors.ContainsKey("fullName"));
        if (!valid)
        {
            Assert.Equal([Codes.TooLong], errors["organizationName"]);
        }
    }

    [Theory]
    [InlineData("ayse@demir", Codes.Invalid)]
    [InlineData("ayse demir@x.com", Codes.Invalid)]
    [InlineData("@x.com", Codes.Invalid)]
    [InlineData("", Codes.Required)]
    public void AC2_invalid_email_rejected(string email, string code) =>
        Assert.Equal([code], Validate(Valid() with { Email = email })["email"]);

    [Fact]
    public void AC2_email_is_trimmed_before_check() =>
        Assert.False(Validate(Valid() with { Email = "  ayse@demir.com.tr " }).ContainsKey("email"));

    [Theory]
    [InlineData(11, Codes.TooShort)]
    [InlineData(12, null)]
    [InlineData(128, null)]
    [InlineData(129, Codes.TooLong)]
    [InlineData(0, Codes.Required)]
    public void AC2_password_length_boundaries_without_composition_rules(int length, string? code)
    {
        // Yalnız tek tür karakter: bileşim kuralı yok (R3).
        var errors = Validate(Valid() with { Password = new string('a', length) });

        if (code is null)
        {
            Assert.False(errors.ContainsKey("password"));
        }
        else
        {
            Assert.Equal([code], errors["password"]);
        }
    }

    [Theory]
    [InlineData("TRY", true)]
    [InlineData("USD", true)]
    [InlineData("EUR", true)]
    [InlineData("GBP", false)]
    [InlineData(null, false)]
    public void AC1_currency_is_one_of_three(string? currency, bool valid) =>
        Assert.Equal(valid, !Validate(Valid() with { Currency = currency }).ContainsKey("currency"));
}
