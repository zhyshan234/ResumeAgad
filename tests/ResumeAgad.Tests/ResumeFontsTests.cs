using ResumeAgad.Core.Layout;

namespace ResumeAgad.Tests;

public class ResumeFontsTests
{
    [Theory]
    [InlineData("")]
    [InlineData("José Peña, ₱150,000 – “Čeština” • Ελληνικά")]
    [InlineData("Jose\u0301")]
    [InlineData("spaces\u00A0of\u2003every\tkind")]
    public void Characters_the_fonts_have_are_not_reported(string text) =>
        Assert.Empty(ResumeFonts.FindMissingCharacters(text));

    [Fact]
    public void Missing_characters_are_named_once_in_order() =>
        Assert.Equal(["李", "明", "👍🏽"], ResumeFonts.FindMissingCharacters("李明 Alex 李 👍🏽"));

    [Fact]
    public void Invisible_characters_are_not_reported() =>
        Assert.Empty(ResumeFonts.FindMissingCharacters("\u2068+63 2 5550 0142\u2069"));
}
