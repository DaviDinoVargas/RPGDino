using Nexus.Domain.Rooms;

namespace Nexus.UnitTests.Domain;

public sealed class RoomCodeTests
{
    [Fact]
    public void Generate_UsesUnambiguousAlphabet()
    {
        for (var i = 0; i < 200; i++)
        {
            var code = RoomCode.Generate();
            Assert.Equal(RoomCode.Length, code.Value.Length);
            Assert.All(code.Value, c => Assert.Contains(c, RoomCode.Alphabet));
            Assert.DoesNotContain('0', code.Value);
            Assert.DoesNotContain('O', code.Value);
            Assert.DoesNotContain('1', code.Value);
            Assert.DoesNotContain('I', code.Value);
        }
    }

    [Fact]
    public void Generate_IsNotPredictable()
    {
        var codes = Enumerable.Range(0, 1000).Select(_ => RoomCode.Generate().Value).ToHashSet();
        Assert.Equal(1000, codes.Count);
    }

    [Theory]
    [InlineData("abcd-efgh", "ABCDEFGH")]
    [InlineData(" ABCD EFGH ", "ABCDEFGH")]
    [InlineData("23456789", "23456789")]
    public void TryParse_NormalizesInput(string input, string expected)
    {
        Assert.True(RoomCode.TryParse(input, out var code));
        Assert.Equal(expected, code!.Value);
        Assert.Equal($"{expected[..4]}-{expected[4..]}", code.Display);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ABC")]
    [InlineData("ABCDEFG0")]
    [InlineData("ABCDEFGHJ")]
    public void TryParse_RejectsInvalidCodes(string input) => Assert.False(RoomCode.TryParse(input, out _));
}
