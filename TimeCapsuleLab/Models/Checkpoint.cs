
namespace TimeCapsuleLab.Models
{
    public class Checkpoint
    {
        //SHA-256 идентификатор конкретной капсулы / SHA-256 identifier of a specific capsule
        public string PuzzleId { get; set; } = string.Empty;

        //Количество уже выполненных операций / Number of already completed operations
        public int CompletedSteps { get; set; }

        //Промежуточный результат математических вычислений / Intermediate result of mathematical calculations
        public string CurrentY { get; set; } = string.Empty;
    }
}
