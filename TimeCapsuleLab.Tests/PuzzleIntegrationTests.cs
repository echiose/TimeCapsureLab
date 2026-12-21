
using System;
using System.Globalization;
using System.Numerics;
using System.Threading.Tasks;
using TimeCapsuleLab.Services;
using Xunit;

namespace TimeCapsuleLab.Tests
{
    public class PuzzleIntegrationTests
    {
        [Theory]
        [InlineData(1)]
        [InlineData(10)]
        public async Task CreateAndSolvePuzzle_ShouldRestoreMessage(int t)
        {
            // Arrange
            string originalMessage =
                "Hello from Time Capsule Lab!";

            // Act: Create an encrypted capsule.
            var puzzle = await PuzzleService.CreatePuzzleAsync(
                originalMessage,
                t
            );

            // Verify public parameters.
            BigInteger n = BigInteger.Parse(
                puzzle.N,
                CultureInfo.InvariantCulture
            );

            Assert.Equal(2048, n.GetBitLength());
            Assert.Equal(t, puzzle.T);

            // Act: Solve the puzzle without secret factors.
            string decryptedMessage =
                await PuzzleSolverService.SolvePuzzleAsync(puzzle);

            // Assert: Both messages must match.
            Assert.Equal(originalMessage, decryptedMessage);
        }
    }
}
