using AwesomeAssertions;
using Xunit;

namespace SampleKit.UnitTests;

public class SampleOptionsTest
{
    [Fact]
    public void Parse_ReadsTheSizeOfTheWindow()
    {
        SampleOptions.Parse([]).Size.Should().Be((1280, 720));
        SampleOptions.Parse(["--size", "3840x2160"]).Size.Should().Be((3840, 2160));
    }

    [Theory]
    [InlineData("4K")]
    [InlineData("1280x")]
    [InlineData("0x720")]
    public void Parse_RefusesAnotherSize(string size)
    {
        var parse = () => SampleOptions.Parse(["--size", size]);
        parse.Should().Throw<ArgumentException>();
    }
}
