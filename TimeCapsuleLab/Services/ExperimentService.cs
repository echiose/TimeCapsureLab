
using System;
using System.Numerics;
using System.Threading.Tasks;
using TimeCapsuleLab.Models;

namespace TimeCapsuleLab.Services
{
    public class ExperimentService
    {
        public static async Task<ExperimentResult> RunAsync(
            string message,
            int t)
        {
            if (string.IsNullOrWhiteSpace(message))
                throw new ArgumentException(
                    "Message cannot be empty.");

            if (t < 1)
                throw new ArgumentOutOfRangeException(nameof(t));

            // Step 1: Create capsule and measure creation.
            PuzzleCreationResult creation =
                await PuzzleService.CreatePuzzleWithMetricsAsync(
                    message, t);

            Puzzle puzzle = creation.Puzzle;

            BigInteger n = BigInteger.Parse(puzzle.N);

            ExperimentResult result = new ExperimentResult
            {
                NBits = (int)n.GetBitLength(),
                T = t,
                KeygenTimeMs = creation.KeyGenerationTimeMs,
                CreateTimeMs = creation.CreationTimeMs
            };

            // Step 2: Solve capsule and measure computation.
            using SolverController controller =
                new SolverController();

            try
            {
                string decrypted =
                    await PuzzleSolverService.SolvePuzzleAsync(
                        puzzle,
                        controller: controller
                    );

                // Authentication succeeded and text matches.
                result.DecryptOk = decrypted == message;
            }
            catch (Exception ex)
            {
                result.DecryptOk = false;
                result.ErrorMessage = ex.Message;
            }
            finally
            {
                // Active sequential computation time.
                result.SolveTimeMs =
                    controller.ElapsedMilliseconds;
            }

            return result;
        }
    }
}
