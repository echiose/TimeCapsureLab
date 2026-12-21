
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using TimeCapsuleLab.Models;
using TimeCapsuleLab.Services;

namespace TimeCapsuleLab.Services


{
    public class PuzzleService
    {

        public static async Task<Puzzle> CreatePuzzleAsync(
            string message,
            int t)
        {
            PuzzleCreationResult result =
                await CreatePuzzleWithMetricsAsync(message, t);

            return result.Puzzle;
        }


        public static async Task<PuzzleCreationResult>
            CreatePuzzleWithMetricsAsync(string message, int t)
        {
            if (string.IsNullOrWhiteSpace(message))
                throw new ArgumentException(
                    "Message cannot be empty.", nameof(message));

            if (t < 1)
                throw new ArgumentOutOfRangeException(nameof(t));

            return await Task.Run(() =>
            {
                Stopwatch creationTimer = Stopwatch.StartNew();

                // Measure cryptographic parameter generation.
                Stopwatch keygenTimer = Stopwatch.StartNew();
                // Step 1: Generate cryptographic parameters.
                var (p, q, n, phi, a) =
                    CryptographyService.GenerateParameters();

                keygenTimer.Stop();

                double keygenMs = keygenTimer.Elapsed.TotalMilliseconds;

                // Step 2: Calculate the fast puzzle result.
                BigInteger y =
                    CryptographyService.GeneratePuzzleResult(
                        a, n, phi, t);

                // Step 3: Generate a random AES-256 key
                byte[] key = RandomNumberGenerator.GetBytes(32);

                try
                {
                    // Step 4: Derive the SHA-256 mask.
                    byte[] mask =
                        CryptographyService.GenerateMask(y, n);
                    // Step 5: Wrap the AES key.
                    byte[] wrappedKey =
                        CryptographyService.WrapKey(key, mask);
                    // Step 6: Generate authenticated data.
                    byte[] aad =
                        CryptographyService.GenerateAad(
                            1, n, a, t);

                    // Step 7: Encrypt the message.
                    var (nonce, ciphertext, tag) =
                        CryptographyService.EncryptMessage(
                            message, key, aad);

                    // Step 8: Create the public puzzle.
                    Puzzle puzzle = new Puzzle
                    {
                        Version = 1,

                        N = n.ToString(CultureInfo.InvariantCulture),

                        A = a.ToString(CultureInfo.InvariantCulture),

                        T = t,

                        WrappedKey = Convert.ToBase64String(wrappedKey),

                        Nonce = Convert.ToBase64String(nonce),

                        Ciphertext = Convert.ToBase64String(ciphertext),

                        Tag = Convert.ToBase64String(tag)
                    };

                    creationTimer.Stop();

                    return new PuzzleCreationResult
                    {
                        Puzzle = puzzle,

                        KeyGenerationTimeMs = keygenMs,

                        CreationTimeMs =
                            creationTimer.Elapsed.TotalMilliseconds
                    };
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(key);
                }
            });
        }


        public static async Task SavePuzzleAsync(
            Puzzle puzzle,
            string filePath)
        {
            if (puzzle == null)
                throw new ArgumentNullException(nameof(puzzle));

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            };

            string json = JsonSerializer.Serialize(
                puzzle,
                options
            );

            await File.WriteAllTextAsync(filePath, json);
        }


    }
}

