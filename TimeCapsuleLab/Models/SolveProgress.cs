
namespace TimeCapsuleLab.Models
{
    public class SolveProgress
    {
        // количество выполененых операций / completed operations 
        public int CompletedSteps { get; set; }

        // количество операций / total operations 
        public int TotalSteps { get; set; }

        //Активное время вычислений в миллисекундах / 
        public double ElapsedMilliseconds { get; set; }

        public double Percentage =>
            TotalSteps > 0
                ? (double)CompletedSteps / TotalSteps * 100
                : 0;
        // скорость вычислений / 
        public double SquaringsPerSecond =>
            ElapsedMilliseconds > 0
                ? CompletedSteps / (ElapsedMilliseconds / 1000.0)
                : 0;
    }
}
