
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Threading.Tasks;
using TimeCapsuleLab.Models;

namespace TimeCapsuleLab.Services
{
    public class BenchmarkService
    {
        public static async Task<List<BenchmarkResult>> RunAsync(
            Puzzle puzzle)
        {
            if (puzzle == null)
                throw new ArgumentNullException(nameof(puzzle));

            return await Task.Run(() =>
            {
                BigInteger n = BigInteger.Parse(
                    puzzle.N,
                    CultureInfo.InvariantCulture);

                BigInteger a = BigInteger.Parse(
                    puzzle.A,
                    CultureInfo.InvariantCulture);

                if (n.GetBitLength() != 2048 ||
                    a <= 1 || a >= n ||
                    BigInteger.GreatestCommonDivisor(a, n) != 1)
                {
                    throw new ArgumentException(
                        "Invalid benchmark parameters.");
                }

                int[] testValues =
                {
                    1000, 5000, 10000, 50000, 100000
                };

                List<BenchmarkResult> results = new();

                // Warm up the calculations before measuring.
                BigInteger warmup = a;

                for (int i = 0; i < 100; i++)
                {
                    warmup = (warmup * warmup) % n;
                }

                GC.KeepAlive(warmup);

                foreach (int t in testValues)
                {
                    for (int run = 1; run <= 5; run++)
                    {
                        BigInteger currentY = a;

                        Stopwatch stopwatch =
                            Stopwatch.StartNew();

                        for (int i = 0; i < t; i++)
                        {
                            currentY =
                                (currentY * currentY) % n;
                        }

                        stopwatch.Stop();

                        GC.KeepAlive(currentY);

                        results.Add(new BenchmarkResult
                        {
                            NBits = (int)n.GetBitLength(),
                            T = t,
                            RunNumber = run,
                            SolveTimeMs =
                                stopwatch.Elapsed.TotalMilliseconds
                        });
                    }
                }

                return results;
            });
        }
    }
}
