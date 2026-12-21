namespace TimeCapsuleLab.Models
{
    public class PuzzleCreationResult
    {
        // The puzzle that was created.
        public Puzzle Puzzle { get; set; } = new Puzzle();
        // The time taken to generate the puzzle key in milliseconds.
        public double KeyGenerationTimeMs { get; set; }
        // The time taken to create the puzzle in milliseconds.
        public double CreationTimeMs { get; set; }
    }
}
