
using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using TimeCapsuleLab.Models;
using TimeCapsuleLab.Services;
using Xunit;

namespace TimeCapsuleLab.Tests
{
    public class PuzzleTamperingTests
    {
        private static string TamperBase64(string original) // Helper method to tamper with a Base64-encoded string.
        {
            byte[] bytes = Convert.FromBase64String(original);

            if (bytes.Length == 0)
                throw new ArgumentException("Cannot tamper with empty data.");

            // Change exactly one bit.
            bytes[0] ^= 0x01;

            return Convert.ToBase64String(bytes);
        }

        [Theory]
        [InlineData("Ciphertext")]
        [InlineData("Tag")]
        [InlineData("WrappedKey")]
        public async Task TamperedPuzzle_ShouldFailAuthentication(
            string field)
        {
            // Arrange
            Puzzle puzzle = await PuzzleService.CreatePuzzleAsync(
                "Secret test message",
                10
            );

            // Act: Tamper with one cryptographic field.
            switch (field)
            {
                case "Ciphertext":
                    puzzle.Ciphertext =
                        TamperBase64(puzzle.Ciphertext);
                    break;

                case "Tag":
                    puzzle.Tag =
                        TamperBase64(puzzle.Tag);
                    break;

                case "WrappedKey":
                    puzzle.WrappedKey =
                        TamperBase64(puzzle.WrappedKey);
                    break;
            }

            // Assert: AES-GCM authentication must fail.
            await Assert.ThrowsAsync<AuthenticationTagMismatchException>(
                () => PuzzleSolverService.SolvePuzzleAsync(puzzle)
            );
        }


        [Theory]
        [InlineData("N")]
        [InlineData("A")]
        [InlineData("T")]
        public async Task TamperedPublicParameters_ShouldFail(
            string field)
        {
            // Arrange: create a valid puzzle.
            Puzzle puzzle = await PuzzleService.CreatePuzzleAsync(
                "Testing public parameters",
                10
            );

            // Act: modify one public parameter.
            switch (field)
            {
                case "N":
                    puzzle.N = (
                        System.Numerics.BigInteger.Parse(puzzle.N) + 2
                    ).ToString();
                    break;

                case "A":
                    puzzle.A = (
                        System.Numerics.BigInteger.Parse(puzzle.A) + 1
                    ).ToString();
                    break;

                case "T":
                    puzzle.T += 1;
                    break;
            }

            // Assert: the modified puzzle must not be accepted.
            await Assert.ThrowsAnyAsync<Exception>(
                () => PuzzleSolverService.SolvePuzzleAsync(puzzle)
            );
        }





    }
}
