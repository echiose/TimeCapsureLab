namespace TimeCapsuleLab.Models
{
    public class BenchmarkResult
    {
        // The number of bits in the modulus N /Размер модуля в битах
        public int NBits { get; set; }
        // The number of squarings to perform /Количество операций
        public int T { get; set; }
        // The number of the run /Номер прогона
        public int RunNumber { get; set; }
        // The time taken to solve the puzzle in milliseconds /Время решения в миллисекундах
        public double SolveTimeMs { get; set; }
        // The number of squarings per second /Количество операций в секунду
        public double SquaringsPerSecond =>
            SolveTimeMs > 0
                ? T / (SolveTimeMs / 1000.0)
                : 0;
    }
}
