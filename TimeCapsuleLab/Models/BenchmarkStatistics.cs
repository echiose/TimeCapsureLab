
namespace TimeCapsuleLab.Models
{
    public class BenchmarkStatistics
    {
        // The number of bits in the modulus N /Размер модуля в битах
        public int NBits { get; set; }
        // The number of squarings to perform /Количество операций
        public int T { get; set; }
        // The number of runs performed /Количество прогонов
        public int RunCount { get; set; }
        // The mean time taken to solve the puzzle in milliseconds /Среднее время решения в миллисекундах
        public double MeanTimeMs { get; set; }
        // The standard deviation of the solve times in milliseconds /Стандартное отклонение времени решения в миллисекундах
        public double StandardDeviationMs { get; set; }
        // The average speed of squarings per second /Средняя скорость операций в секунду
        public double AverageSpeed { get; set; }
    }
}
