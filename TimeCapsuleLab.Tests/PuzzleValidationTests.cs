
using System;
using System.IO;
using System.Numerics;
using System.Text.Json;
using System.Threading.Tasks;
using TimeCapsuleLab.Models;
using TimeCapsuleLab.Services;
using Xunit;

namespace TimeCapsuleLab.Tests
{
    public class PuzzleValidationTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task CreatePuzzle_InvalidT_ShouldFail(int t)
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
                () => PuzzleService.CreatePuzzleAsync(
                    "Test message", t
                )
            );
        }

        [Theory]
        [InlineData("N")]
        [InlineData("A")]
        public async Task SolvePuzzle_InvalidParameters_ShouldFail(
            string field)
        {
            Puzzle puzzle = await PuzzleService.CreatePuzzleAsync(
                "Test message", 10
            );

            if (field == "N")
                puzzle.N = "0";

            if (field == "A")
                puzzle.A = puzzle.N;

            await Assert.ThrowsAsync<ArgumentException>(
                () => PuzzleSolverService.SolvePuzzleAsync(puzzle)
            );
        }

        [Fact]
        public void Deserialize_CorruptedJson_ShouldFail()
        {
            string corruptedJson =
                "{ \"version\": 1, \"n\": ";

            Assert.Throws<JsonException>(() =>
            {
                JsonSerializer.Deserialize<Puzzle>(corruptedJson);
            });
        }
    }
}
