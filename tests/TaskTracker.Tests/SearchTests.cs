namespace TaskTracker.Tests;

// Text is matched without regard to case in any alphabet, not only A to Z.
public class SearchTests : ApiTestBase
{
    [Theory]
    [InlineData("?search=отчет")]
    [InlineData("?search=ОТЧЕТ")]
    [InlineData("?search=ГОДИШЕН ОТ")]
    [InlineData("?search=ИВАН")]
    [InlineData("?search=Финанси")]
    [InlineData("?assignee=ИВАН петров")]
    public async Task Cyrillic_IsMatchedInAnyCase(string query)
    {
        await CreateAsync(new { title = "Годишен Отчет", assignee = "Иван Петров", tags = new[] { "ФИНАНСИ" } });
        await CreateAsync("друга задача");

        Assert.Equal(["Годишен Отчет"], await TitlesAsync(query));
    }

    [Theory]
    [InlineData("%")]
    [InlineData("_")]
    public async Task WildcardCharacters_AreSearchedLiterally(string term)
    {
        await CreateAsync("plain");
        await CreateAsync($"with {term} sign");

        Assert.Equal([$"with {term} sign"], await TitlesAsync($"?search={Uri.EscapeDataString(term)}"));
    }
}
