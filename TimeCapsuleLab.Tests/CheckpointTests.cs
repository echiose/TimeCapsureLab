
using System;
using System.IO;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using TimeCapsuleLab.Models;
using TimeCapsuleLab.Services;
using Xunit;

namespace TimeCapsuleLab.Tests
{
    public class CheckpointTests
    {
        private static string CreateTempPath()
        {
            return System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                $"checkpoint-{Guid.NewGuid():N}.json"
            );
        }

        [Fact]
        public async Task LoadCheckpoint_FromAnotherPuzzle_ShouldFail()
        {
            // Arrange
            Puzzle puzzleA =
                await PuzzleService.CreatePuzzleAsync("Message A", 10);

            Puzzle puzzleB =
                await PuzzleService.CreatePuzzleAsync("Message B", 10);

            SolverState state = new SolverState
            {
                CurrentY = BigInteger.Parse(puzzleA.A),
                CompletedSteps = 0,
                TotalSteps = puzzleA.T,
                IsPaused = true
            };

            string path = CreateTempPath();

            try
            {
                await CheckpointService.SaveCheckpointAsync(
                    puzzleA, state, path
                );

                // Act & Assert
                await Assert.ThrowsAsync<InvalidDataException>(
                    () => CheckpointService.LoadCheckpointAsync(
                        puzzleB, path
                    )
                );
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(11)]
        public async Task LoadCheckpoint_InvalidSteps_ShouldFail(
            int completedSteps)
        {
            Puzzle puzzle =
                await PuzzleService.CreatePuzzleAsync(
                    "Checkpoint test", 10
                );

            string path = CreateTempPath();

            try
            {
                Checkpoint checkpoint = new Checkpoint
                {
                    PuzzleId =
                        CheckpointService.GeneratePuzzleId(puzzle),

                    CompletedSteps = completedSteps,

                    CurrentY = puzzle.A
                };

                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy =
                        JsonNamingPolicy.SnakeCaseLower
                };

                string json =
                    JsonSerializer.Serialize(checkpoint, options);

                await File.WriteAllTextAsync(path, json);

                await Assert.ThrowsAsync<InvalidDataException>(
                    () => CheckpointService.LoadCheckpointAsync(
                        puzzle, path
                    )
                );
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        [Fact]
        public async Task SaveAndLoadCheckpoint_ShouldRestoreState()
        {
            Puzzle puzzle =
                await PuzzleService.CreatePuzzleAsync(
                    "Restore checkpoint test", 10
                );

            BigInteger n = BigInteger.Parse(puzzle.N);
            BigInteger a = BigInteger.Parse(puzzle.A);

            // Compute exactly three sequential steps.
            BigInteger y = a;

            for (int i = 0; i < 3; i++)
            {
                y = (y * y) % n;
            }

            SolverState originalState = new SolverState
            {
                CurrentY = y,
                CompletedSteps = 3,
                TotalSteps = puzzle.T,
                IsPaused = true
            };

            string path = CreateTempPath();

            try
            {
                await CheckpointService.SaveCheckpointAsync(
                    puzzle, originalState, path
                );

                SolverState restoredState =
                    await CheckpointService.LoadCheckpointAsync(
                        puzzle, path
                    );

                Assert.Equal(
                    originalState.CompletedSteps,
                    restoredState.CompletedSteps
                );

                Assert.Equal(
                    originalState.CurrentY,
                    restoredState.CurrentY
                );

                Assert.Equal(
                    originalState.TotalSteps,
                    restoredState.TotalSteps
                );
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }



        [Fact]
        public async Task ResumeFromCheckpoint_ShouldRestoreOriginalMessage()
        {
            // Arrange
            const string originalMessage = "Testing checkpoint resume";
            const int totalSteps = 1000;
            const int completedSteps = 400;

            Puzzle puzzle = await PuzzleService.CreatePuzzleAsync(
                originalMessage, totalSteps
            );

            // Solve the puzzle normally.
            string continuousResult =
                await PuzzleSolverService.SolvePuzzleAsync(puzzle);

            // Simulate 400 completed modular squarings.
            BigInteger n = BigInteger.Parse(puzzle.N);
            BigInteger currentY = BigInteger.Parse(puzzle.A);

            for (int i = 0; i < completedSteps; i++)
            {
                currentY = (currentY * currentY) % n;
            }

            SolverState state = new SolverState
            {
                CurrentY = currentY,
                CompletedSteps = completedSteps,
                TotalSteps = totalSteps,
                IsPaused = true
            };

            string path = CreateTempPath();

            try
            {
                // Save checkpoint.
                await CheckpointService.SaveCheckpointAsync(
                    puzzle, state, path
                );

                // Load checkpoint.
                SolverState restoredState =
                    await CheckpointService.LoadCheckpointAsync(
                        puzzle, path
                    );

                // Resume from the saved state.
                string resumedResult =
                    await PuzzleSolverService.SolvePuzzleAsync(
                        puzzle,
                        initialState: restoredState
                    );

                // Assert
                Assert.Equal(originalMessage, continuousResult);
                Assert.Equal(originalMessage, resumedResult);
                Assert.Equal(continuousResult, resumedResult);
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }


        [Fact]
        public async Task TamperedCheckpointY_ShouldFailDecryption()
        {
            // Arrange
            Puzzle puzzle = await PuzzleService.CreatePuzzleAsync(
                "Protected message", 10
            );

            BigInteger n = BigInteger.Parse(puzzle.N);
            BigInteger a = BigInteger.Parse(puzzle.A);

            // Calculate three correct steps.
            BigInteger correctY = a;

            for (int i = 0; i < 3; i++)
            {
                correctY = (correctY * correctY) % n;
            }

            // Replace Y with another valid group element.
            BigInteger tamperedY = (correctY * a) % n;

            Assert.NotEqual(correctY, tamperedY);
            Assert.Equal(
                BigInteger.One,
                BigInteger.GreatestCommonDivisor(tamperedY, n)
            );

            SolverState state = new SolverState
            {
                CurrentY = tamperedY,
                CompletedSteps = 3,
                TotalSteps = puzzle.T,
                IsPaused = true
            };

            string path = CreateTempPath();

            try
            {
                await CheckpointService.SaveCheckpointAsync(
                    puzzle, state, path
                );

                SolverState restoredState =
                    await CheckpointService.LoadCheckpointAsync(
                        puzzle, path
                    );

                // Checkpoint loads, but authentication must fail.
                await Assert.ThrowsAsync<AuthenticationTagMismatchException>(
                    () => PuzzleSolverService.SolvePuzzleAsync(
                        puzzle,
                        initialState: restoredState
                    )
                );
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }


    }
}
