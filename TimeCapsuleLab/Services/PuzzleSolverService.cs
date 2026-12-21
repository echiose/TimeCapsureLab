
using System;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Threading.Tasks;
using TimeCapsuleLab.Models;
using System.Diagnostics;
using System.Threading;

namespace TimeCapsuleLab.Services
{
    public class PuzzleSolverService
    {
        public static async Task<string> SolvePuzzleAsync(
            Puzzle puzzle,
            IProgress<SolveProgress>? progress = null,
            SolverController? controller = null,
            SolverState? initialState = null)

        {
            if (puzzle == null)
                throw new ArgumentNullException(nameof(puzzle));

            // Step 1: Validate public parameters.
            if (puzzle.Version != 1 || puzzle.T < 1)
                throw new ArgumentException("Invalid puzzle parameters.");

            BigInteger n = BigInteger.Parse(
                puzzle.N, CultureInfo.InvariantCulture);

            BigInteger a = BigInteger.Parse(
                puzzle.A, CultureInfo.InvariantCulture);

            if (n.GetBitLength() != 2048 ||
                a <= 1 || a >= n ||
                BigInteger.GreatestCommonDivisor(a, n) != 1)
            {
                throw new ArgumentException(
                    "Invalid puzzle parameters.");
            }

            //Step 2: Decode cryptographic data.
            byte[] wrappedKey =
                Convert.FromBase64String(puzzle.WrappedKey);

            byte[] nonce =
                Convert.FromBase64String(puzzle.Nonce);

            byte[] ciphertext =
                Convert.FromBase64String(puzzle.Ciphertext);

            byte[] tag =
                Convert.FromBase64String(puzzle.Tag);

            if (wrappedKey.Length != 32 ||
                nonce.Length != 12 ||
                tag.Length != 16)
            {
                throw new ArgumentException(
                    "Invalid encrypted data lengths.");
            }

            // Step 3: Sequential solving in a background task.

            BigInteger y = await Task.Run(() =>
            {
                BigInteger currentY = initialState?.CurrentY ?? a;
                int startStep = initialState?.CompletedSteps ?? 0;

                if (startStep < 0 || startStep > puzzle.T)
                    throw new ArgumentOutOfRangeException(
                        nameof(initialState));

                if (currentY < 1 || currentY >= n ||
                    BigInteger.GreatestCommonDivisor(currentY, n) != 1)
                {
                    throw new ArgumentException(
                        "Invalid initial solver state.");
                }

                SolverController activeController =
                    controller ?? new SolverController();

                bool ownsController = controller == null;

                try
                {
                    activeController.Initialize(
                        currentY,
                        startStep,
                        puzzle.T);

                    activeController.Start();

                    double lastReport = 0;

                    for (int i = startStep; i < puzzle.T; i++)
                    {
                        activeController.WaitIfPaused();

                        currentY = (currentY * currentY) % n;

                        activeController.UpdateState(currentY, i + 1);

                        double elapsed =
                            activeController.ElapsedMilliseconds;

                        if (elapsed - lastReport >= 100 ||
                            i == puzzle.T - 1)
                        {
                            progress?.Report(new SolveProgress
                            {
                                CompletedSteps = i + 1,
                                TotalSteps = puzzle.T,
                                ElapsedMilliseconds = elapsed
                            });

                            lastReport = elapsed;
                        }
                    }

                    activeController.Stop();

                    return currentY;
                }
                finally
                {
                    activeController.Stop();

                    if (ownsController)
                        activeController.Dispose();
                }
            });

            // Step 4: Recreate the SHA-256 mask.
            byte[] mask =
                CryptographyService.GenerateMask(y, n);

            // Step 5: Recover the AES key using XOR.
            byte[] key =
                CryptographyService.WrapKey(wrappedKey, mask);

            try
            {
                // Step 6: Recreate authenticated data.
                byte[] aad = CryptographyService.GenerateAad(
                    puzzle.Version, n, a, puzzle.T);

                // Step 7: Decrypt and authenticate.
                return CryptographyService.DecryptMessage(
                    ciphertext, key, nonce, tag, aad);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
                CryptographicOperations.ZeroMemory(mask);
            }

        }

    }
}
