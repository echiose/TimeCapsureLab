
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using TimeCapsuleLab.Models;

namespace TimeCapsuleLab.Services
{
    public class CsvExportService
    {
        public static async Task ExportBenchmarkAsync(
            IEnumerable<BenchmarkResult> results,
            string filePath)
        {
            if (results == null)
                throw new ArgumentNullException(nameof(results));

            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException(
                    "File path cannot be empty.",
                    nameof(filePath));

            StringBuilder csv = new StringBuilder();

            // CSV header
            csv.AppendLine(
                "n_bits,t,run_number,T_solve_ms,Squarings_per_s"
            );

            foreach (BenchmarkResult result in results)
            {
                csv.AppendLine(string.Join(",",
                    result.NBits.ToString(CultureInfo.InvariantCulture),
                    result.T.ToString(CultureInfo.InvariantCulture),
                    result.RunNumber.ToString(CultureInfo.InvariantCulture),
                    result.SolveTimeMs.ToString(
                        "F4", CultureInfo.InvariantCulture),
                    result.SquaringsPerSecond.ToString(
                        "F2", CultureInfo.InvariantCulture)
                ));
            }

            await File.WriteAllTextAsync(
                filePath,
                csv.ToString(),
                new UTF8Encoding(false)
            );
        }


        public static async Task ExportExperimentsAsync(
            IEnumerable<ExperimentResult> results,
            string filePath)
        {
            if (results == null)
                throw new ArgumentNullException(nameof(results));

            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException(
                    "File path cannot be empty.", nameof(filePath));

            StringBuilder csv = new StringBuilder();

            csv.AppendLine(
                "run_number,n_bits,t,T_keygen_ms,T_create_ms," +
                "T_solve_ms,squarings_per_s,decrypt_ok,error_message"
            );

            int runNumber = 1;

            foreach (ExperimentResult result in results)
            {
                // Escape CSV fields containing special characters.
                string error = "\"" +
                    result.ErrorMessage.Replace("\"", "\"\"") + "\"";

                csv.AppendLine(string.Join(",",
                    runNumber.ToString(CultureInfo.InvariantCulture),
                    result.NBits.ToString(CultureInfo.InvariantCulture),
                    result.T.ToString(CultureInfo.InvariantCulture),
                    result.KeygenTimeMs.ToString("F4",
                        CultureInfo.InvariantCulture),
                    result.CreateTimeMs.ToString("F4",
                        CultureInfo.InvariantCulture),
                    result.SolveTimeMs.ToString("F4",
                        CultureInfo.InvariantCulture),
                    result.SquaringsPerSecond.ToString("F2",
                        CultureInfo.InvariantCulture),
                    result.DecryptOk ? "true" : "false",
                    error
                ));

                runNumber++;
            }

            await File.WriteAllTextAsync(
                filePath,
                csv.ToString(),
                new UTF8Encoding(false)
            );
        }



    }
}
