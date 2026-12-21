
using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TimeCapsuleLab.Models;
using System.IO;
using System.Threading.Tasks;

namespace TimeCapsuleLab.Services
{
    public class CheckpointService
    {
        public static string GeneratePuzzleId(Puzzle puzzle)
        {
            if (puzzle == null)
                throw new ArgumentNullException(nameof(puzzle));

            var canonical = new
            {
                version = puzzle.Version,
                n = puzzle.N,
                a = puzzle.A,
                t = puzzle.T,
                wrapped_key = puzzle.WrappedKey,
                nonce = puzzle.Nonce,
                ciphertext = puzzle.Ciphertext,
                tag = puzzle.Tag
            };

            string json = JsonSerializer.Serialize(canonical);

            byte[] data = Encoding.UTF8.GetBytes(json);

            byte[] hash = SHA256.HashData(data);

            return Convert.ToHexString(hash).ToLowerInvariant();
        }


        public static async Task SaveCheckpointAsync(
            Puzzle puzzle,
            SolverState state,
            string filePath)
        {
            if (puzzle == null)
                throw new ArgumentNullException(nameof(puzzle));

            if (state == null)
                throw new ArgumentNullException(nameof(state));

            if (state.CompletedSteps < 0 ||
                state.CompletedSteps > puzzle.T)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(state.CompletedSteps));
            }

            var checkpoint = new Checkpoint
            {
                PuzzleId = GeneratePuzzleId(puzzle),

                CompletedSteps = state.CompletedSteps,

                CurrentY = state.CurrentY.ToString(
                    CultureInfo.InvariantCulture)
            };

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            };

            string json = JsonSerializer.Serialize(
                checkpoint, options);

            await File.WriteAllTextAsync(filePath, json);
        }



        public static async Task<SolverState> LoadCheckpointAsync(
            Puzzle puzzle,
            string filePath)
        {
            if (puzzle == null)
                throw new ArgumentNullException(nameof(puzzle));

            string json = await File.ReadAllTextAsync(filePath);

            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            };

            Checkpoint checkpoint =
                JsonSerializer.Deserialize<Checkpoint>(json, options)
                ?? throw new InvalidDataException(
                    "Invalid checkpoint file.");

            string expectedId = GeneratePuzzleId(puzzle);

            if (checkpoint.PuzzleId != expectedId)
            {
                throw new InvalidDataException(
                    "Checkpoint belongs to another puzzle.");
            }

            if (checkpoint.CompletedSteps < 0 ||
                checkpoint.CompletedSteps > puzzle.T)
            {
                throw new InvalidDataException(
                    "Invalid completed steps.");
            }

            if (!System.Numerics.BigInteger.TryParse(
                checkpoint.CurrentY,
                CultureInfo.InvariantCulture,
                out var currentY))
            {
                throw new InvalidDataException(
                    "Invalid current Y value.");
            }

            var n = System.Numerics.BigInteger.Parse(
                puzzle.N, CultureInfo.InvariantCulture);

            if (currentY < 1 || currentY >= n ||
                System.Numerics.BigInteger.GreatestCommonDivisor(
                    currentY, n) != 1)
            {
                throw new InvalidDataException(
                    "Checkpoint Y is outside the valid group.");
            }

            return new SolverState
            {
                CurrentY = currentY,
                CompletedSteps = checkpoint.CompletedSteps,
                TotalSteps = puzzle.T,
                IsPaused = true
            };
        }

    }
}
