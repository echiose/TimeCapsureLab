
using System;
using System.Collections.Generic;
using System.Linq;
using TimeCapsuleLab.Models;

namespace TimeCapsuleLab.Services
{
    public class BenchmarkStatisticsService
    {
        public static List<BenchmarkStatistics> Calculate(
            IEnumerable<BenchmarkResult> results)
        {
            if (results == null)
                throw new ArgumentNullException(nameof(results));

            return results
                .GroupBy(r => new { r.NBits, r.T })
                .OrderBy(g => g.Key.NBits)
                .ThenBy(g => g.Key.T)
                .Select(group =>
                {
                    int count = group.Count();

                    double meanTime =
                        group.Average(r => r.SolveTimeMs);

                    // Sample standard deviation.
                    double variance = count > 1
                        ? group.Sum(r =>
                            Math.Pow(
                                r.SolveTimeMs - meanTime, 2
                            )) / (count - 1)
                        : 0;

                    double standardDeviation =
                        Math.Sqrt(variance);

                    double averageSpeed =
                        group.Average(
                            r => r.SquaringsPerSecond
                        );

                    return new BenchmarkStatistics
                    {
                        NBits = group.Key.NBits,
                        T = group.Key.T,
                        RunCount = count,
                        MeanTimeMs = meanTime,
                        StandardDeviationMs =
                            standardDeviation,
                        AverageSpeed = averageSpeed
                    };
                })
                .ToList();
        }
    }
}
